namespace Kolinsky.Core;

public static class DataUrl
{
    /// <summary>Decodes <c>data:image/png;base64,....</c>. Returns false for anything else.</summary>
    public static bool TryDecode(string? dataUrl, out byte[] bytes, out string mimeType)
    {
        bytes = Array.Empty<byte>();
        mimeType = "";
        if (string.IsNullOrEmpty(dataUrl) || !dataUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return false;
        var comma = dataUrl.IndexOf(',');
        if (comma < 0) return false;
        var header = dataUrl.Substring(5, comma - 5);
        if (!header.EndsWith(";base64", StringComparison.OrdinalIgnoreCase)) return false;
        mimeType = header[..^";base64".Length];
        if (!mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            bytes = Convert.FromBase64String(dataUrl[(comma + 1)..]);
            return bytes.Length > 0;
        }
        catch (FormatException)
        {
            bytes = Array.Empty<byte>();
            return false;
        }
    }

    public static string ExtensionFor(string mimeType) => mimeType.ToLowerInvariant() switch
    {
        "image/png" => ".png",
        "image/jpeg" or "image/jpg" => ".jpg",
        "image/webp" => ".webp",
        "image/gif" => ".gif",
        _ => ".png",
    };

    /// <summary>Guesses the type from the first bytes of a file.</summary>
    public static string SniffMimeType(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
            && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
        if (b.Length >= 4 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8') return "image/gif";
        return "";
    }
}
