using RipNConvert.Core.Models;
using RipNConvert.Core.Services;
using Xunit;

namespace RipNConvert.Core.Tests;

public class HistoryServiceTests : IDisposable
{
    private readonly string _filePath = Path.Combine(Path.GetTempPath(), $"ripnconvert-history-{Guid.NewGuid()}.json");

    [Fact]
    public void Add_ThenLoad_RoundTripsEntry()
    {
        var service = new HistoryService(_filePath);
        var entry = new HistoryEntry("My video", JobType.Mp3Download, @"C:\Downloads\My video.mp3", DateTime.UtcNow);

        service.Add(entry);
        var loaded = service.Load();

        Assert.Single(loaded);
        Assert.Equal(entry, loaded[0]);
    }

    [Fact]
    public void Add_InsertsNewestFirst()
    {
        var service = new HistoryService(_filePath);
        service.Add(new HistoryEntry("First", JobType.Mp3Download, null, DateTime.UtcNow));
        service.Add(new HistoryEntry("Second", JobType.Mp3Download, null, DateTime.UtcNow));

        var loaded = service.Load();

        Assert.Equal("Second", loaded[0].Title);
        Assert.Equal("First", loaded[1].Title);
    }

    [Fact]
    public void Add_BeyondMaxEntries_DropsOldest()
    {
        var service = new HistoryService(_filePath);
        for (var i = 0; i < 105; i++)
            service.Add(new HistoryEntry($"Entry {i}", JobType.Mp3Download, null, DateTime.UtcNow));

        var loaded = service.Load();

        Assert.Equal(100, loaded.Count);
        Assert.Equal("Entry 104", loaded[0].Title);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsEmptyList()
    {
        var service = new HistoryService(_filePath);

        Assert.Empty(service.Load());
    }

    [Fact]
    public void Load_WhenFileCorrupt_FallsBackToEmptyList()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, "{ not valid json ");
        var service = new HistoryService(_filePath);

        Assert.Empty(service.Load());
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }
}
