using System.Text.Json;

namespace Kolinsky.Core;

/// <summary>What the page sends back for one request.</summary>
public sealed record GenerationResult(
    string? Id,
    bool Ok,
    string? Url,
    string? DataUrl,
    long? Seed,
    string? Error)
{
    /// <summary>
    /// Reads a message like <c>{ "api": "perchance-image-api", "result": { "id", "ok", "url", ... } }</c>.
    /// Returns null when the message is not from the image page.
    /// </summary>
    public static GenerationResult? TryParseMessage(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // WebView2 may hand us a JSON string that itself holds JSON.
            if (root.ValueKind == JsonValueKind.String)
                return TryParseMessage(root.GetString());

            if (root.ValueKind != JsonValueKind.Object) return null;
            if (!root.TryGetProperty("api", out var api) || api.ValueKind != JsonValueKind.String
                || api.GetString() != PerchanceEndpoint.ApiTag)
                return null;
            if (!root.TryGetProperty("result", out var r) || r.ValueKind != JsonValueKind.Object)
                return null;

            return new GenerationResult(
                Id: ReadString(r, "id"),
                Ok: r.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True,
                Url: ReadString(r, "url"),
                DataUrl: ReadString(r, "dataUrl"),
                Seed: ReadLong(r, "seed"),
                Error: ReadString(r, "error"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) ? v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number => v.GetRawText(),
            _ => null,
        } : null;

    private static long? ReadLong(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n)) return n;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return (long)d;
        if (v.ValueKind == JsonValueKind.String && long.TryParse(v.GetString(), out var s)) return s;
        return null;
    }
}
