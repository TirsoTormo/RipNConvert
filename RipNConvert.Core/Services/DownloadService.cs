using System.Diagnostics;
using System.Text.RegularExpressions;
using RipNConvert.Core.Models;
using YoutubeDLSharp;
using YoutubeDLSharp.Options;

namespace RipNConvert.Core.Services;

/// <summary>
/// All interaction with yt-dlp and ffmpeg: analyzing videos, downloading MP4/MP3,
/// and converting local files. No reference to WPF whatsoever.
/// </summary>
public class DownloadService
{
    private static readonly Regex DurationRegex = new(@"Duration:\s*(\d+):(\d\d):(\d\d(?:\.\d+)?)", RegexOptions.Compiled);
    private static readonly Regex TimeRegex = new(@"time=(\d+):(\d\d):(\d\d(?:\.\d+)?)", RegexOptions.Compiled);

    private readonly string _toolsDir;
    private readonly YoutubeDL _ytdl;
    private readonly Dictionary<Guid, CancellationTokenSource> _running = new();

    public string YtDlpPath { get; }
    public string FFmpegPath { get; }
    public bool ToolsReady => File.Exists(YtDlpPath) && File.Exists(FFmpegPath);

    public DownloadService(string? toolsDirectory = null)
    {
        _toolsDir = toolsDirectory ?? Path.Combine(AppContext.BaseDirectory, "tools");
        Directory.CreateDirectory(_toolsDir);

        YtDlpPath = Path.Combine(_toolsDir, Utils.YtDlpBinaryName);
        FFmpegPath = Path.Combine(_toolsDir, Utils.FfmpegBinaryName);

        _ytdl = new YoutubeDL
        {
            YoutubeDLPath = YtDlpPath,
            FFmpegPath = FFmpegPath,
            OverwriteFiles = false,
        };
    }

    /// <summary>Downloads yt-dlp.exe / ffmpeg.exe into the tools/ folder if they're missing.</summary>
    public async Task EnsureToolsAsync(IProgress<string>? statusProgress = null, CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(YtDlpPath))
            {
                statusProgress?.Report("Downloading yt-dlp...");
                await Utils.DownloadYtDlp(_toolsDir);
            }
            if (!File.Exists(FFmpegPath))
            {
                statusProgress?.Report("Downloading ffmpeg...");
                await Utils.DownloadFFmpeg(_toolsDir);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // TaskCanceledException also fires on network timeouts (not just when the caller's ct is
            // canceled), so we only let the exception through "raw" if the caller's ct was truly canceled.
            throw new DownloadServiceException(
                "Couldn't download yt-dlp/ffmpeg. Check your Internet connection.", ex);
        }
    }

    public async Task<VideoInfo> GetVideoInfoAsync(string url, CancellationToken ct = default)
    {
        RequireTools();

        var result = await _ytdl.RunVideoDataFetch(url, ct);
        if (!result.Success || result.Data is null)
            throw new DownloadServiceException(BuildErrorMessage(result.ErrorOutput, url));

        var data = result.Data;
        var heights = (data.Formats ?? [])
            .Where(f => f.Height is > 0 && f.VideoCodec is not (null or "none"))
            .Select(f => f.Height!.Value)
            .Distinct()
            .OrderDescending()
            .ToList();

        return new VideoInfo
        {
            Url = url,
            Title = string.IsNullOrWhiteSpace(data.Title) ? url : data.Title,
            Duration = TimeSpan.FromSeconds(data.Duration ?? 0),
            ThumbnailUrl = data.Thumbnail,
            AvailableVideoHeights = heights,
        };
    }

    public async Task DownloadVideoAsync(DownloadJob job, CancellationToken ct = default)
    {
        RequireTools();

        var format = job.VideoHeight is int h
            ? $"bestvideo[height<={h}]+bestaudio/best[height<={h}]"
            : "bestvideo+bestaudio/best";

        var options = new OptionSet
        {
            WindowsFilenames = true,
            TrimFilenames = 150,
        };

        await RunTrackedAsync(job, ct, async cts =>
        {
            _ytdl.OutputFolder = job.DestinationFolder;
            _ytdl.OutputFileTemplate = "%(title)s.%(ext)s";

            var progress = new Progress<DownloadProgress>(p => ApplyProgress(job, p));
            var result = await _ytdl.RunVideoDownload(
                job.Url!, format, DownloadMergeFormat.Mp4,
                ct: cts.Token, progress: progress, overrideOptions: options);

            if (!result.Success)
                throw new DownloadServiceException(BuildErrorMessage(result.ErrorOutput, job.Url!));

            job.OutputFilePath = result.Data;
        });
    }

    public async Task DownloadAudioAsync(DownloadJob job, CancellationToken ct = default)
    {
        RequireTools();

        var options = new OptionSet
        {
            WindowsFilenames = true,
            TrimFilenames = 150,
            EmbedThumbnail = true,
            EmbedMetadata = true,
            PostprocessorArgs = new MultiValue<string>([$"ExtractAudio:-b:a {job.AudioBitrateKbps}k"]),
        };

        await RunTrackedAsync(job, ct, async cts =>
        {
            _ytdl.OutputFolder = job.DestinationFolder;
            _ytdl.OutputFileTemplate = "%(title)s.%(ext)s";

            var progress = new Progress<DownloadProgress>(p => ApplyProgress(job, p));
            var result = await _ytdl.RunAudioDownload(
                job.Url!, AudioConversionFormat.Mp3,
                ct: cts.Token, progress: progress, overrideOptions: options);

            if (!result.Success)
                throw new DownloadServiceException(BuildErrorMessage(result.ErrorOutput, job.Url!));

            job.OutputFilePath = result.Data;
        });
    }

    /// <summary>Converts a local MP4 to MP3 using ffmpeg directly (without going through yt-dlp).</summary>
    public async Task ConvertLocalFileToMp3Async(DownloadJob job, CancellationToken ct = default)
    {
        RequireTools();
        if (!File.Exists(job.LocalFilePath))
            throw new DownloadServiceException($"File not found: {job.LocalFilePath}");

        var fileName = Utils.Sanitize(Path.GetFileNameWithoutExtension(job.LocalFilePath!));
        var outputPath = Path.Combine(job.DestinationFolder, $"{fileName}.mp3");

        await RunTrackedAsync(job, ct, async cts =>
        {
            await RunFfmpegConversionAsync(job, outputPath, cts.Token);
            job.OutputFilePath = outputPath;
        });
    }

    public void Cancel(Guid jobId)
    {
        if (_running.TryGetValue(jobId, out var cts))
            cts.Cancel();
    }

    private async Task RunTrackedAsync(DownloadJob job, CancellationToken ct, Func<CancellationTokenSource, Task> work)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _running[job.Id] = cts;
        job.Status = JobStatus.Running;
        job.ErrorMessage = null;

        try
        {
            await work(cts);
            job.ProgressPercent = 100;
            job.Status = JobStatus.Completed;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            job.Status = JobStatus.Canceled;
            throw;
        }
        catch (DownloadServiceException ex)
        {
            job.Status = JobStatus.Failed;
            job.ErrorMessage = ex.Message;
            throw;
        }
        catch (Exception ex)
        {
            // Covers OperationCanceledException/TaskCanceledException that do NOT come from a real
            // cancellation (e.g. internal HttpClient timeouts), so they don't slip through unhandled.
            job.Status = JobStatus.Failed;
            job.ErrorMessage = ex.Message;
            throw new DownloadServiceException($"Unexpected error: {ex.Message}", ex);
        }
        finally
        {
            _running.Remove(job.Id);
        }
    }

    private async Task RunFfmpegConversionAsync(DownloadJob job, string outputPath, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = FFmpegPath,
            ArgumentList =
            {
                "-y", "-i", job.LocalFilePath!,
                "-vn", "-b:a", $"{job.AudioBitrateKbps}k",
                outputPath,
            },
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var totalDuration = TimeSpan.Zero;

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;

            if (totalDuration == TimeSpan.Zero)
            {
                var dm = DurationRegex.Match(e.Data);
                if (dm.Success) totalDuration = ParseTimestamp(dm);
            }

            var tm = TimeRegex.Match(e.Data);
            if (tm.Success && totalDuration > TimeSpan.Zero)
            {
                var current = ParseTimestamp(tm);
                job.ProgressPercent = Math.Clamp(current.TotalSeconds / totalDuration.TotalSeconds * 100, 0, 100);
            }
        };

        try
        {
            process.Start();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            throw;
        }

        if (process.ExitCode != 0)
            throw new DownloadServiceException("ffmpeg couldn't convert the file.");
    }

    private void RequireTools()
    {
        if (!ToolsReady)
            throw new DownloadServiceException("yt-dlp or ffmpeg aren't available. Restart the app to download them.");
    }

    private static void TryKill(Process process)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        catch { /* the process may have already exited */ }
    }

    private static TimeSpan ParseTimestamp(Match m) =>
        new(0, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), (int)double.Parse(m.Groups[3].Value));

    private static void ApplyProgress(DownloadJob job, DownloadProgress p)
    {
        job.ProgressPercent = Math.Clamp(p.Progress * 100, 0, 100);
        job.Speed = string.IsNullOrWhiteSpace(p.DownloadSpeed) ? null : p.DownloadSpeed;
        job.Eta = int.TryParse(p.ETA, out var etaSeconds) ? TimeSpan.FromSeconds(etaSeconds) : null;
    }

    private static string BuildErrorMessage(string[]? errorOutput, string url)
    {
        var joined = errorOutput is { Length: > 0 } ? string.Join(Environment.NewLine, errorOutput) : "";

        if (joined.Contains("Private video", StringComparison.OrdinalIgnoreCase))
            return "This video is private and can't be downloaded.";
        if (joined.Contains("Unsupported URL", StringComparison.OrdinalIgnoreCase) || joined.Contains("is not a valid URL", StringComparison.OrdinalIgnoreCase))
            return $"'{url}' is not a valid video URL.";
        if (joined.Contains("Video unavailable", StringComparison.OrdinalIgnoreCase))
            return "This video is unavailable.";
        if (joined.Contains("Unable to download webpage", StringComparison.OrdinalIgnoreCase)
            || joined.Contains("getaddrinfo failed", StringComparison.OrdinalIgnoreCase)
            || joined.Contains("Failed to resolve", StringComparison.OrdinalIgnoreCase)
            || joined.Contains("Network is unreachable", StringComparison.OrdinalIgnoreCase))
            return "No Internet connection, or the service isn't responding.";

        return string.IsNullOrWhiteSpace(joined) ? "Unknown error while processing the video." : joined;
    }
}
