using System.Reflection;

namespace RipNConvert.Core.Services;

/// <summary>
/// Single source of truth for reading and comparing the app's version. Git tags (e.g. "v0.1")
/// parse to a 3-part Version with Build = -1, while the assembly's own version is always
/// 4-part (e.g. 0.1.0.0). Both are normalized here so "0.1" and "0.1.0.0" compare as equal.
/// </summary>
public static class AppVersion
{
    public static Version Current => Normalize(
        Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0));

    public static string Label => $"version {Current.Major}.{Current.Minor}.{Current.Build}";

    public static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));

    /// <summary>Parses a release tag like "v0.2" into a normalized Version. Returns false for garbage tags.</summary>
    public static bool TryParseTag(string tag, out Version version)
    {
        var trimmed = tag.TrimStart('v', 'V');
        if (Version.TryParse(trimmed, out var parsed))
        {
            version = Normalize(parsed);
            return true;
        }

        version = new Version(0, 0, 0);
        return false;
    }
}
