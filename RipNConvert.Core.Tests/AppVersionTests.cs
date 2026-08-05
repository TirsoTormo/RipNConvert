using RipNConvert.Core.Services;
using Xunit;

namespace RipNConvert.Core.Tests;

public class AppVersionTests
{
    [Fact]
    public void TryParseTag_NormalizesThreePartTagToMatchFourPartAssemblyVersion()
    {
        // "v0.1" parses to Version(0,1,-1,-1); the assembly's own version is always 0.1.0.0.
        // Without normalization these would never compare equal and the updater would loop forever.
        Assert.True(AppVersion.TryParseTag("v0.1", out var tagVersion));
        var assemblyStyle = AppVersion.Normalize(new Version(0, 1, 0, 0));

        Assert.Equal(assemblyStyle, tagVersion);
    }

    [Fact]
    public void TryParseTag_StripsLeadingV()
    {
        Assert.True(AppVersion.TryParseTag("v0.2", out var version));
        Assert.Equal(new Version(0, 2, 0), version);
    }

    [Fact]
    public void TryParseTag_NewerTagComparesGreater()
    {
        AppVersion.TryParseTag("v0.2", out var newer);
        AppVersion.TryParseTag("v0.1", out var older);

        Assert.True(newer > older);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-version")]
    [InlineData("latest")]
    public void TryParseTag_ReturnsFalseForGarbage(string tag)
    {
        Assert.False(AppVersion.TryParseTag(tag, out _));
    }
}
