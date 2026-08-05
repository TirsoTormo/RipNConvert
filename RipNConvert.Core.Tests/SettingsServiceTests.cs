using RipNConvert.Core.Models;
using RipNConvert.Core.Services;
using Xunit;

namespace RipNConvert.Core.Tests;

public class SettingsServiceTests : IDisposable
{
    private readonly string _filePath = Path.Combine(Path.GetTempPath(), $"ripnconvert-settings-{Guid.NewGuid()}.json");

    [Fact]
    public void SaveThenLoad_RoundTripsSettings()
    {
        var service = new SettingsService(_filePath);
        service.Save(new AppSettings { DestinationFolder = @"C:\Downloads" });

        var loaded = service.Load();

        Assert.Equal(@"C:\Downloads", loaded.DestinationFolder);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaults()
    {
        var service = new SettingsService(_filePath);

        var loaded = service.Load();

        Assert.Equal("", loaded.DestinationFolder);
    }

    [Fact]
    public void Load_WhenFileCorrupt_FallsBackToDefaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, "{ not valid json ");
        var service = new SettingsService(_filePath);

        var loaded = service.Load();

        Assert.Equal("", loaded.DestinationFolder);
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }
}
