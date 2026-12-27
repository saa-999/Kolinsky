using System.Text;
using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class WhatsAppStickerTests
{
    private static byte[] WebP(string chunk, byte[] data, int length = 64)
    {
        var b = new byte[Math.Max(length, 20 + data.Length)];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(b, 0);
        Encoding.ASCII.GetBytes("WEBP").CopyTo(b, 8);
        Encoding.ASCII.GetBytes(chunk).CopyTo(b, 12);
        data.CopyTo(b, 20);
        return b;
    }

    // 512 is stored as 511 in the extended format: 0x01FF, low byte first.
    private static byte[] Extended(int length = 64) =>
        WebP("VP8X", new byte[] { 0x10, 0, 0, 0, 0xFF, 0x01, 0, 0xFF, 0x01, 0 }, length);

    [Fact]
    public void Reads_the_size_of_all_three_webp_kinds()
    {
        Assert.True(WhatsAppSticker.TryReadWebPSize(Extended(), out var w, out var h));
        Assert.Equal((512, 512), (w, h));

        // Lossy: start code, then 512 x 768.
        Assert.True(WhatsAppSticker.TryReadWebPSize(
            WebP("VP8 ", new byte[] { 0, 0, 0, 0x9D, 0x01, 0x2A, 0x00, 0x02, 0x00, 0x03 }), out w, out h));
        Assert.Equal((512, 768), (w, h));

        // Lossless: 14 bits each of width - 1 and height - 1, here 511 and 767.
        const int bits = 511 | 767 << 14;
        Assert.True(WhatsAppSticker.TryReadWebPSize(
            WebP("VP8L", new byte[] { 0x2F, bits & 0xFF, bits >> 8 & 0xFF, bits >> 16 & 0xFF, bits >> 24 & 0xFF }), out w, out h));
        Assert.Equal((512, 768), (w, h));
    }

    [Fact]
    public void Accepts_only_512_by_512_webp_up_to_100_kb()
    {
        Assert.True(WhatsAppSticker.IsValid(Extended()));
        Assert.True(WhatsAppSticker.IsValid(Extended(WhatsAppSticker.MaxBytes)));
        Assert.False(WhatsAppSticker.IsValid(Extended(WhatsAppSticker.MaxBytes + 1)));
        Assert.False(WhatsAppSticker.IsValid(
            WebP("VP8 ", new byte[] { 0, 0, 0, 0x9D, 0x01, 0x2A, 0x00, 0x02, 0x00, 0x03 })));
    }

    [Fact]
    public void Rejects_files_that_are_not_webp()
    {
        var png = new byte[64];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(png, 0);
        Assert.False(WhatsAppSticker.IsValid(png));
        Assert.False(WhatsAppSticker.IsValid(Array.Empty<byte>()));
        Assert.False(WhatsAppSticker.IsValid(Extended()[..25]));
    }
}
