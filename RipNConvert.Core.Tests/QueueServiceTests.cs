using RipNConvert.Core.Models;
using RipNConvert.Core.Services;
using Xunit;

namespace RipNConvert.Core.Tests;

public class QueueServiceTests : IDisposable
{
    private readonly string _filePath = Path.Combine(Path.GetTempPath(), $"ripnconvert-queue-{Guid.NewGuid()}.json");

    [Fact]
    public void SaveThenLoad_RoundTripsJob()
    {
        var service = new QueueService(_filePath);
        var job = new DownloadJob
        {
            Type = JobType.Mp3Download,
            Url = "https://example.com/video",
            AudioBitrateKbps = 320,
            DestinationFolder = @"C:\Downloads",
            DisplayTitle = "My video",
            Status = JobStatus.Queued,
        };

        service.Save([job]);
        var loaded = service.Load();

        Assert.Single(loaded);
        Assert.Equal(job.Url, loaded[0].Url);
        Assert.Equal(job.DestinationFolder, loaded[0].DestinationFolder);
        Assert.Equal(job.AudioBitrateKbps, loaded[0].AudioBitrateKbps);
        Assert.Equal(JobStatus.Queued, loaded[0].Status);
    }

    [Fact]
    public void Load_DemotesRunningJobsToPaused()
    {
        var service = new QueueService(_filePath);
        var job = new DownloadJob { Type = JobType.Mp4Download, Url = "https://example.com", DestinationFolder = @"C:\Downloads", Status = JobStatus.Running };
        service.Save([job]);

        var loaded = service.Load();

        Assert.Equal(JobStatus.Paused, loaded[0].Status);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsEmptyList()
    {
        var service = new QueueService(_filePath);

        Assert.Empty(service.Load());
    }

    [Fact]
    public void Load_WhenFileCorrupt_FallsBackToEmptyList()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, "{ not valid json ");
        var service = new QueueService(_filePath);

        Assert.Empty(service.Load());
    }

    public void Dispose()
    {
        if (File.Exists(_filePath)) File.Delete(_filePath);
    }
}
