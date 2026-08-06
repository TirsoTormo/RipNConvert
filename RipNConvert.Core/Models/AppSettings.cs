namespace RipNConvert.Core.Models;

public class AppSettings
{
    public string DestinationFolder { get; set; } = "";
    public DateTime? LastToolUpdateUtc { get; set; }
    public int AudioBitrateKbps { get; set; } = 192;
    public bool IsMp3Mode { get; set; }
    public double UiScale { get; set; } = 1.0;
    public bool AutoCheckUpdates { get; set; } = true;
    public long? DownloadRateLimitBytesPerSecond { get; set; }
    public string OutputFileTemplate { get; set; } = "%(title)s.%(ext)s";
    public string ThemeMode { get; set; } = "Dark";
}
