using RipNConvert.Core.Services;
using Xunit;

namespace RipNConvert.Core.Tests;

public class DownloadServiceErrorMessageTests
{
    [Fact]
    public void PrivateVideo_ReturnsFriendlyMessage()
    {
        var message = DownloadService.BuildErrorMessage(["ERROR: Private video"], "https://youtu.be/x");
        Assert.Equal("This content is private and can't be downloaded.", message);
    }

    [Fact]
    public void PrivateAccount_ReturnsFriendlyMessage()
    {
        // Instagram/TikTok phrase this as "account" rather than "video" - both must match.
        var message = DownloadService.BuildErrorMessage(["ERROR: [Instagram] This account is private"], "https://instagram.com/x");
        Assert.Equal("This content is private and can't be downloaded.", message);
    }

    [Fact]
    public void LoginRequired_ReturnsFriendlyMessage()
    {
        var message = DownloadService.BuildErrorMessage(["ERROR: [Facebook] You need to log in to access this content"], "https://facebook.com/x");
        Assert.Equal("This content requires logging in and can't be downloaded.", message);
    }

    [Fact]
    public void RateLimited_ReturnsFriendlyMessage()
    {
        var message = DownloadService.BuildErrorMessage(["ERROR: [Instagram] Requested content is not available, rate-limit reached"], "https://instagram.com/x");
        Assert.Equal("The site is rate-limiting requests right now. Try again in a bit.", message);
    }

    [Fact]
    public void UnsupportedUrl_ReturnsFriendlyMessageWithUrl()
    {
        var message = DownloadService.BuildErrorMessage(["Unsupported URL: foo"], "not-a-url");
        Assert.Equal("'not-a-url' is not a valid video URL.", message);
    }

    [Fact]
    public void InvalidUrlPhrasing_ReturnsFriendlyMessage()
    {
        var message = DownloadService.BuildErrorMessage(["'x' is not a valid URL"], "x");
        Assert.Equal("'x' is not a valid video URL.", message);
    }

    [Fact]
    public void VideoUnavailable_ReturnsFriendlyMessage()
    {
        var message = DownloadService.BuildErrorMessage(["ERROR: Video unavailable"], "https://youtu.be/x");
        Assert.Equal("This video is unavailable.", message);
    }

    [Theory]
    [InlineData("Unable to download webpage")]
    [InlineData("getaddrinfo failed")]
    [InlineData("Failed to resolve host")]
    [InlineData("Network is unreachable")]
    public void NetworkFailures_ReturnFriendlyMessage(string rawLine)
    {
        var message = DownloadService.BuildErrorMessage([rawLine], "https://youtu.be/x");
        Assert.Equal("No Internet connection, or the service isn't responding.", message);
    }

    [Fact]
    public void UnrecognizedOutput_IsPassedThroughVerbatim()
    {
        var message = DownloadService.BuildErrorMessage(["ERROR: something weird happened"], "https://youtu.be/x");
        Assert.Equal("ERROR: something weird happened", message);
    }

    [Fact]
    public void EmptyOutput_ReturnsGenericMessage()
    {
        var message = DownloadService.BuildErrorMessage(null, "https://youtu.be/x");
        Assert.Equal("Unknown error while processing the video.", message);
    }
}
