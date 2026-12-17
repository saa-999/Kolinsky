using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class EndpointAndDataUrlTests
{
    [Theory]
    [InlineData("https://user.uploads.dev/file/a.jpeg", true)]
    [InlineData("https://perchance.org/x.png", true)]
    [InlineData("http://user.uploads.dev/file/a.jpeg", false)]
    [InlineData("https://evil.example/user.uploads.dev", false)]
    [InlineData("https://user.uploads.dev.evil.example/a", false)]
    [InlineData("not a url", false)]
    [InlineData(null, false)]
    public void Only_known_image_hosts_are_downloaded(string? url, bool expected)
    {
        Assert.Equal(expected, PerchanceEndpoint.IsAllowedImageUrl(url));
    }

    [Theory]
    [InlineData("https://perchance.org", null, true)]
    [InlineData("https://abc123.perchance.org", null, true)]
    [InlineData("https://kolinsky.local", "kolinsky.local", true)]
    [InlineData("https://kolinsky.local", null, false)]
    [InlineData("https://notperchance.org", null, false)]
    public void Message_sources_are_checked(string source, string? local, bool expected)
    {
        Assert.Equal(expected, PerchanceEndpoint.IsAllowedMessageSource(source, local));
    }

    [Fact]
    public void Decodes_png_data_url()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3 };
        var url = "data:image/png;base64," + Convert.ToBase64String(png);
        Assert.True(DataUrl.TryDecode(url, out var bytes, out var mime));
        Assert.Equal("image/png", mime);
        Assert.Equal(png, bytes);
        Assert.Equal("image/png", DataUrl.SniffMimeType(bytes));
    }

    [Theory]
    [InlineData("data:text/html;base64,PGI+")]
    [InlineData("data:image/png,plain")]
    [InlineData("data:image/png;base64,@@@")]
    [InlineData("https://x/y.png")]
    public void Rejects_bad_data_urls(string url)
    {
        Assert.False(DataUrl.TryDecode(url, out _, out _));
    }

    [Fact]
    public void Sniffs_jpeg()
    {
        Assert.Equal("image/jpeg", DataUrl.SniffMimeType(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }));
        Assert.Equal(".jpg", DataUrl.ExtensionFor("image/jpeg"));
    }
}
