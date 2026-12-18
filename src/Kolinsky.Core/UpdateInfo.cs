using System.Globalization;
using System.Text.Json;

namespace Kolinsky.Core;

/// <summary>
/// The newest published release, read from the GitHub "latest release" answer.
/// </summary>
public sealed record UpdateInfo(
    Version Version,
    string Tag,
    string PageUrl,
    string ZipUrl,
    string ZipName,
    string? Sha256,
    string Notes)
{
    public const string Owner = "saa-999";
    public const string Repo = "Kolinsky";
    public const string LatestReleaseApi = $"https://api.github.com/repos/{Owner}/{Repo}/releases/latest";
    public const string ReleasesPage = $"https://github.com/{Owner}/{Repo}/releases";
    public const string ZipPrefix = "Kolinsky-win-x64";

    /// <summary>How long to wait between automatic checks.</summary>
    public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(24);

    /// <summary>
    /// Reads a release from GitHub's JSON. Returns null when the JSON is not a usable
    /// release: a draft, a pre-release, a tag that is not a version, or no Windows zip.
    /// </summary>
    public static UpdateInfo? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (GetBool(root, "draft") || GetBool(root, "prerelease")) return null;

            var tag = GetString(root, "tag_name");
            var version = ParseVersion(tag);
            if (tag == null || version == null) return null;

            if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
                return null;

            foreach (var asset in assets.EnumerateArray())
            {
                var name = GetString(asset, "name");
                var url = GetString(asset, "browser_download_url");
                if (name == null || url == null) continue;
                if (!name.StartsWith(ZipPrefix, StringComparison.OrdinalIgnoreCase) ||
                    !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                if (!IsGitHubUrl(url)) continue;

                return new UpdateInfo(
                    version,
                    tag,
                    GetString(root, "html_url") ?? ReleasesPage,
                    url,
                    name,
                    ParseSha256(GetString(asset, "digest")),
                    GetString(root, "body") ?? "");
            }
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>"v0.2.1", "0.2.1" or "0.2.1.0" become 0.2.1. Anything else is null.</summary>
    public static Version? ParseVersion(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim();
        if (t.StartsWith('v') || t.StartsWith('V')) t = t[1..];
        var plus = t.IndexOfAny(new[] { '+', '-' });
        if (plus >= 0) t = t[..plus];
        if (!Version.TryParse(t, out var v)) return null;
        return Normalize(v);
    }

    /// <summary>Drops the fourth part and fills missing parts with 0 so 0.2.1 equals 0.2.1.0.</summary>
    public static Version Normalize(Version v) =>
        new(v.Major, Math.Max(v.Minor, 0), Math.Max(v.Build, 0));

    public bool IsNewerThan(Version current) => Version > Normalize(current);

    /// <summary>True when an automatic check is due.</summary>
    public static bool ShouldAutoCheck(bool enabled, DateTimeOffset? lastCheck, DateTimeOffset now) =>
        enabled && (lastCheck == null || now - lastCheck.Value >= CheckInterval || lastCheck.Value > now);

    /// <summary>"sha256:ABC..." becomes "abc...". Other or missing digests give null.</summary>
    public static string? ParseSha256(string? digest)
    {
        if (string.IsNullOrWhiteSpace(digest)) return null;
        const string prefix = "sha256:";
        if (!digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var hex = digest[prefix.Length..].Trim().ToLowerInvariant();
        if (hex.Length != 64 || !hex.All(Uri.IsHexDigit)) return null;
        return hex;
    }

    /// <summary>Downloads are only taken from GitHub over HTTPS.</summary>
    public static bool IsGitHubUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) &&
        u.Scheme == Uri.UriSchemeHttps &&
        (u.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
         u.Host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase) ||
         u.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase));

    public string VersionText => Version.ToString(3);

    private static string? GetString(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static bool GetBool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.True;
}
