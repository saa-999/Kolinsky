namespace Kolinsky.Core;

/// <summary>
/// WhatsApp's rules for a static sticker, from https://github.com/WhatsApp/stickers
/// (Android/README.md): a WebP file of exactly 512 x 512 pixels and at most 100 KB,
/// with a transparent background.
/// </summary>
public static class WhatsAppSticker
{
    public const int Size = 512;
    public const int MaxBytes = 100 * 1000; // 100 KB, counted the strict way
    public const string Extension = ".webp";

    /// <summary>True when the bytes are a WebP image that WhatsApp accepts as a static sticker.</summary>
    public static bool IsValid(ReadOnlySpan<byte> file) =>
        file.Length <= MaxBytes
        && TryReadWebPSize(file, out var width, out var height)
        && width == Size && height == Size;

    /// <summary>Reads the image size from the start of a WebP file.</summary>
    public static bool TryReadWebPSize(ReadOnlySpan<byte> b, out int width, out int height)
    {
        width = height = 0;
        if (b.Length < 30 || DataUrl.SniffMimeType(b) != "image/webp") return false;

        var chunk = b.Slice(12, 4);
        var data = b[20..];
        if (chunk.SequenceEqual("VP8X"u8)) // extended file, used when there is transparency
        {
            width = 1 + (data[4] | data[5] << 8 | data[6] << 16);
            height = 1 + (data[7] | data[8] << 8 | data[9] << 16);
            return true;
        }
        if (chunk.SequenceEqual("VP8L"u8)) // lossless
        {
            if (data[0] != 0x2F) return false;
            width = 1 + (data[1] | (data[2] & 0x3F) << 8);
            height = 1 + (data[2] >> 6 | data[3] << 2 | (data[4] & 0x0F) << 10);
            return true;
        }
        if (chunk.SequenceEqual("VP8 "u8)) // lossy
        {
            if (data[3] != 0x9D || data[4] != 0x01 || data[5] != 0x2A) return false;
            width = (data[6] | data[7] << 8) & 0x3FFF;
            height = (data[8] | data[9] << 8) & 0x3FFF;
            return true;
        }
        return false;
    }
}
