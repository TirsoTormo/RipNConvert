using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

namespace RipNConvert.Core.Services;

public record UpdateInfo(Version Version, string TagName, string DownloadUrl, string ChecksumUrl, string ReleaseUrl, string? Body);

/// <summary>
/// Checks GitHub Releases for a newer RipNConvert build and, when possible, downloads and
/// hot-swaps the running .exe. No reference to WPF - the caller decides how to shut down.
/// </summary>
public class UpdateService
{
    private const string Owner = "TirsoTormo";
    private const string Repo = "RipNConvert";
    private const string ExeAssetName = "RipNConvert.exe";
    private const string ChecksumAssetName = "RipNConvert.exe.sha256";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("RipNConvert-UpdateChecker");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    /// <summary>Returns update info if a newer release exists, or null if up to date / the check failed.</summary>
    public async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await Http.GetAsync(
                $"https://api.github.com/repos/{Owner}/{Repo}/releases/latest", ct);
            if (!response.IsSuccessStatusCode) return null;

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var tagName = root.GetProperty("tag_name").GetString();
            if (tagName is null || !AppVersion.TryParseTag(tagName, out var latest)) return null;
            if (latest <= AppVersion.Current) return null;

            string? exeUrl = null, checksumUrl = null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString();
                var url = asset.GetProperty("browser_download_url").GetString();
                if (name == ExeAssetName) exeUrl = url;
                else if (name == ChecksumAssetName) checksumUrl = url;
            }
            if (exeUrl is null || checksumUrl is null) return null;

            var releaseUrl = root.TryGetProperty("html_url", out var h) ? h.GetString() : null;
            releaseUrl ??= $"https://github.com/{Owner}/{Repo}/releases/latest";
            var body = root.TryGetProperty("body", out var b) ? b.GetString() : null;

            return new UpdateInfo(latest, tagName, exeUrl, checksumUrl, releaseUrl, body);
        }
        catch
        {
            // A failed update check must never break the app - just report "no update available".
            return null;
        }
    }

    /// <summary>True if the running exe's folder can be written to (not e.g. Program Files without elevation).</summary>
    public static bool CanWriteToInstallDir()
    {
        var dir = Path.GetDirectoryName(Environment.ProcessPath);
        if (string.IsNullOrEmpty(dir)) return false;

        try
        {
            var probe = Path.Combine(dir, $".writetest-{Guid.NewGuid():N}");
            File.WriteAllBytes(probe, [0]);
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Downloads the new exe, verifies its SHA256, and swaps it in place of the running one, then
    /// launches it. The caller is responsible for shutting down the current process afterwards.
    /// </summary>
    public async Task ApplyUpdateAsync(UpdateInfo info, IProgress<double>? progress = null, CancellationToken ct = default)
    {
        var currentExe = Environment.ProcessPath
            ?? throw new DownloadServiceException("Couldn't determine the running executable's path.");
        var dir = Path.GetDirectoryName(currentExe)!;
        var newExe = Path.Combine(dir, "RipNConvert.new.exe");
        var oldExe = currentExe + ".old";

        try
        {
            await DownloadFileAsync(info.DownloadUrl, newExe, progress, ct);

            var expectedHash = await FetchExpectedHashAsync(info.ChecksumUrl, ct);
            var actualHash = await ComputeSha256Async(newExe, ct);
            if (!string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
                throw new DownloadServiceException("The downloaded update failed verification. Try again later.");

            if (File.Exists(oldExe)) File.Delete(oldExe);
            File.Move(currentExe, oldExe);
            File.Move(newExe, currentExe);

            Process.Start(new ProcessStartInfo(currentExe) { UseShellExecute = true });
        }
        catch (DownloadServiceException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            throw new DownloadServiceException($"Couldn't apply the update: {ex.Message}", ex);
        }
        finally
        {
            if (File.Exists(newExe))
            {
                try { File.Delete(newExe); } catch { /* best-effort cleanup */ }
            }
        }
    }

    /// <summary>Removes the leftover "*.old" exe from a previous update, if present. Call on startup.</summary>
    public static void CleanupOldExe()
    {
        var currentExe = Environment.ProcessPath;
        if (currentExe is null) return;

        var oldExe = currentExe + ".old";
        if (File.Exists(oldExe))
        {
            try { File.Delete(oldExe); }
            catch { /* may still be locked briefly after relaunch; cleaned up next time */ }
        }
    }

    private static async Task DownloadFileAsync(string url, string destination, IProgress<double>? progress, CancellationToken ct)
    {
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength;
        await using var source = await response.Content.ReadAsStreamAsync(ct);
        await using var destStream = File.Create(destination);

        var buffer = new byte[81920];
        long readTotal = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) > 0)
        {
            await destStream.WriteAsync(buffer.AsMemory(0, read), ct);
            readTotal += read;
            if (totalBytes is > 0)
                progress?.Report((double)readTotal / totalBytes.Value * 100);
        }
    }

    private static async Task<string> FetchExpectedHashAsync(string url, CancellationToken ct)
    {
        var text = await Http.GetStringAsync(url, ct);
        var firstToken = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return firstToken ?? throw new DownloadServiceException("Couldn't read the update's checksum file.");
    }

    private static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct)
    {
        await using var stream = File.OpenRead(filePath);
        var hash = await SHA256.HashDataAsync(stream, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
