using RipNConvert.Core.Models;
using RipNConvert.Core.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== RipNConvert · DownloadService console test ===");

var destinationFolder = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop", "RipNConvertTest");
Directory.CreateDirectory(destinationFolder);
Console.WriteLine($"Destination folder: {destinationFolder}\n");

var service = new DownloadService();

Console.WriteLine($"tools/ -> {service.YtDlpPath}");
if (!service.ToolsReady)
{
    Console.WriteLine("Preparing yt-dlp/ffmpeg (first launch)...");
    var toolsProgress = new Progress<string>(Console.WriteLine);
    try
    {
        await service.EnsureToolsAsync(lastToolUpdateUtc: null, statusProgress: toolsProgress);
    }
    catch (DownloadServiceException ex)
    {
        Console.WriteLine($"ERROR: {ex.Message}");
        return;
    }
}
Console.WriteLine("Tools ready.\n");

while (true)
{
    Console.WriteLine("Paste a video URL, 'convert <path.mp4>', or 'exit':");
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    if (input.StartsWith("convert ", StringComparison.OrdinalIgnoreCase))
    {
        var path = input["convert ".Length..].Trim().Trim('"');
        await RunLocalConvertAsync(path);
        continue;
    }

    await RunUrlFlowAsync(input);
}

Console.WriteLine("Test finished.");
return;

async Task RunUrlFlowAsync(string url)
{
    VideoInfo info;
    try
    {
        Console.WriteLine("Analyzing...");
        info = await service.GetVideoInfoAsync(url);
    }
    catch (DownloadServiceException ex)
    {
        Console.WriteLine($"ERROR: {ex.Message}\n");
        return;
    }

    Console.WriteLine($"Title:      {info.Title}");
    Console.WriteLine($"Duration:   {info.Duration}");
    Console.WriteLine($"Thumbnail:  {info.ThumbnailUrl}");
    Console.WriteLine($"Qualities:  {string.Join(", ", info.AvailableVideoHeights)}");

    Console.WriteLine("\nWhat do you want to do? [1] Download MP4  [2] Download MP3  [other] Skip");
    switch (Console.ReadLine()?.Trim())
    {
        case "1":
            await DownloadMp4Async(url, info);
            break;
        case "2":
            await DownloadMp3Async(url);
            break;
    }
    Console.WriteLine();
}

async Task DownloadMp4Async(string url, VideoInfo info)
{
    Console.WriteLine($"Desired height ({string.Join("/", info.AvailableVideoHeights)}), empty = best:");
    var heightInput = Console.ReadLine()?.Trim();
    int? height = int.TryParse(heightInput, out var h) ? h : null;

    var job = new DownloadJob
    {
        Type = JobType.Mp4Download,
        Url = url,
        VideoHeight = height,
        DestinationFolder = destinationFolder,
        DisplayTitle = info.Title,
    };
    Subscribe(job);

    try
    {
        await service.DownloadVideoAsync(job);
        Console.WriteLine($"\nDone -> {job.OutputFilePath}");
    }
    catch (DownloadServiceException ex)
    {
        Console.WriteLine($"\nERROR: {ex.Message}");
    }
}

async Task DownloadMp3Async(string url)
{
    Console.WriteLine("Desired bitrate (320/192/128):");
    var bitrateInput = Console.ReadLine()?.Trim();
    var bitrate = int.TryParse(bitrateInput, out var b) ? b : 192;

    var job = new DownloadJob
    {
        Type = JobType.Mp3Download,
        Url = url,
        AudioBitrateKbps = bitrate,
        DestinationFolder = destinationFolder,
    };
    Subscribe(job);

    try
    {
        await service.DownloadAudioAsync(job);
        Console.WriteLine($"\nDone -> {job.OutputFilePath}");
    }
    catch (DownloadServiceException ex)
    {
        Console.WriteLine($"\nERROR: {ex.Message}");
    }
}

async Task RunLocalConvertAsync(string path)
{
    Console.WriteLine("Desired bitrate (320/192/128):");
    var bitrateInput = Console.ReadLine()?.Trim();
    var bitrate = int.TryParse(bitrateInput, out var b) ? b : 192;

    var job = new DownloadJob
    {
        Type = JobType.LocalMp4ToMp3,
        LocalFilePath = path,
        AudioBitrateKbps = bitrate,
        DestinationFolder = destinationFolder,
        DisplayTitle = Path.GetFileName(path),
    };
    Subscribe(job);

    try
    {
        await service.ConvertLocalFileToMp3Async(job);
        Console.WriteLine($"\nDone -> {job.OutputFilePath}");
    }
    catch (DownloadServiceException ex)
    {
        Console.WriteLine($"\nERROR: {ex.Message}");
    }
}

void Subscribe(DownloadJob job)
{
    job.PropertyChanged += (_, e) =>
    {
        if (e.PropertyName is nameof(DownloadJob.ProgressPercent) or nameof(DownloadJob.Speed) or nameof(DownloadJob.Eta))
        {
            var speed = job.Speed ?? "-";
            var eta = job.Eta?.ToString(@"mm\:ss") ?? "-";
            Console.Write($"\r{job.ProgressPercent,6:0.0}%  {speed,-12} ETA {eta}   ");
        }
    };
}
