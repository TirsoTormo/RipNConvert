namespace RipNConvert.Core.Services;

/// <summary>Append-only crash/error log at %AppData%\RipNConvert\log.txt. Never throws.</summary>
public static class Logger
{
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RipNConvert", "log.txt");
    private static readonly object WriteLock = new();

    public static void LogError(string context, Exception ex)
    {
        try
        {
            lock (WriteLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
                File.AppendAllText(LogPath, $"[{DateTime.UtcNow:u}] {context}: {ex}{Environment.NewLine}{Environment.NewLine}");
            }
        }
        catch
        {
            // logging must never crash the app
        }
    }
}
