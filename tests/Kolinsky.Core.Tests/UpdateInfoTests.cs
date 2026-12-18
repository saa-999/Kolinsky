using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class UpdateInfoTests
{
    private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static string Release(string tag = "v0.2.1", bool draft = false, bool pre = false,
        string assetName = "Kolinsky-win-x64-v0.2.1.zip",
        string url = "https://github.com/saa-999/Kolinsky/releases/download/v0.2.1/Kolinsky-win-x64-v0.2.1.zip",
        string digest = "sha256:" + Hash) => $$"""
        {
          "tag_name": "{{tag}}",
          "draft": {{(draft ? "true" : "false")}},
          "prerelease": {{(pre ? "true" : "false")}},
          "html_url": "https://github.com/saa-999/Kolinsky/releases/tag/{{tag}}",
          "body": "New look.",
          "assets": [
            { "name": "notes.txt", "browser_download_url": "https://github.com/x/notes.txt" },
            { "name": "{{assetName}}", "browser_download_url": "{{url}}", "digest": "{{digest}}" }
          ]
        }
        """;

    [Fact]
    public void Parses_a_normal_release()
    {
        var info = UpdateInfo.Parse(Release());
        Assert.NotNull(info);
        Assert.Equal(new Version(0, 2, 1), info!.Version);
        Assert.Equal("v0.2.1", info.Tag);
        Assert.Equal("Kolinsky-win-x64-v0.2.1.zip", info.ZipName);
        Assert.Equal(Hash, info.Sha256);
        Assert.Equal("New look.", info.Notes);
        Assert.Equal("0.2.1", info.VersionText);
    }

    [Fact]
    public void Skips_drafts_and_prereleases()
    {
        Assert.Null(UpdateInfo.Parse(Release(draft: true)));
        Assert.Null(UpdateInfo.Parse(Release(pre: true)));
    }

    [Fact]
    public void Needs_a_windows_zip_from_github()
    {
        Assert.Null(UpdateInfo.Parse(Release(assetName: "source.zip")));
        Assert.Null(UpdateInfo.Parse(Release(url: "https://example.com/Kolinsky-win-x64-v0.2.1.zip")));
        Assert.Null(UpdateInfo.Parse(Release(url: "http://github.com/Kolinsky-win-x64-v0.2.1.zip")));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"tag_name":"latest","assets":[]}""")]
    public void Bad_answers_give_null(string json) => Assert.Null(UpdateInfo.Parse(json));

    [Fact]
    public void Missing_or_odd_digest_gives_no_hash()
    {
        Assert.Null(UpdateInfo.Parse(Release(digest: ""))!.Sha256);
        Assert.Null(UpdateInfo.Parse(Release(digest: "md5:abc"))!.Sha256);
        Assert.Null(UpdateInfo.ParseSha256("sha256:xyz"));
        Assert.Equal(Hash, UpdateInfo.ParseSha256("SHA256:" + Hash.ToUpperInvariant()));
    }

    [Theory]
    [InlineData("v0.2.1", "0.2.1")]
    [InlineData("0.2.1", "0.2.1")]
    [InlineData("V1.0", "1.0.0")]
    [InlineData("0.2.1.0", "0.2.1")]
    [InlineData("0.3.0+abc123", "0.3.0")]
    [InlineData("1.2.3-beta", "1.2.3")]
    public void Parses_versions(string text, string expected) =>
        Assert.Equal(Version.Parse(expected), UpdateInfo.ParseVersion(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("latest")]
    public void Bad_versions_give_null(string? text) => Assert.Null(UpdateInfo.ParseVersion(text));

    [Fact]
    public void Compares_with_the_running_version()
    {
        var info = UpdateInfo.Parse(Release())!;
        Assert.True(info.IsNewerThan(new Version(0, 2, 0, 0)));
        Assert.False(info.IsNewerThan(new Version(0, 2, 1, 0)));
        Assert.False(info.IsNewerThan(new Version(0, 3, 0)));
    }

    [Fact]
    public void Checks_at_most_once_a_day()
    {
        var now = new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
        Assert.True(UpdateInfo.ShouldAutoCheck(true, null, now));
        Assert.False(UpdateInfo.ShouldAutoCheck(true, now.AddHours(-3), now));
        Assert.True(UpdateInfo.ShouldAutoCheck(true, now.AddHours(-25), now));
        Assert.True(UpdateInfo.ShouldAutoCheck(true, now.AddDays(2), now)); // clock moved back
        Assert.False(UpdateInfo.ShouldAutoCheck(false, null, now));
    }
}
