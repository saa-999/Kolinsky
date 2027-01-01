namespace Kolinsky.Core;

public sealed class HistoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public string Prompt { get; set; } = "";

    /// <summary>The English text that was sent when the prompt was translated, otherwise null.</summary>
    public string? EnglishPrompt { get; set; }

    public string NegativePrompt { get; set; } = "";
    public string StyleKey { get; set; } = StylePresets.NoneKey;
    public string Resolution { get; set; } = "";
    public double GuidanceScale { get; set; }
    public long? Seed { get; set; }
    public bool RemoveBackground { get; set; }

    /// <summary>
    /// Starred by the user. Favorites don't count toward the history limit and stay when the history is cleared.
    /// Lists saved before this existed have no such field and load as false.
    /// </summary>
    public bool IsFavorite { get; set; }

    /// <summary>The image's hosted address, when the page gave one.</summary>
    public string? RemoteUrl { get; set; }

    /// <summary>File name inside the history folder.</summary>
    public string FileName { get; set; } = "";

    public static HistoryItem From(GenerationOptions o, GenerationResult r, string fileName) => new()
    {
        Prompt = o.Prompt,
        EnglishPrompt = o.EnglishPrompt,
        NegativePrompt = o.NegativePrompt,
        StyleKey = o.StyleKey,
        Resolution = o.Resolution,
        GuidanceScale = o.GuidanceScale,
        Seed = r.Seed ?? o.Seed,
        RemoveBackground = o.RemoveBackground,
        RemoteUrl = r.Url,
        FileName = fileName,
    };

    /// <summary>
    /// True when every word of <paramref name="query"/> appears in the prompt, its translation, the style's name or the seed,
    /// ignoring case. An empty query matches everything.
    /// </summary>
    public bool Matches(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        var style = StylePresets.Find(StyleKey);
        var styleNames = style.Key == StylePresets.NoneKey ? "" : style.NameEn + " " + style.NameAr;
        var haystack = string.Join(" ", Prompt, EnglishPrompt, styleNames, Resolution,
            Seed?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "");
        return query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .All(word => haystack.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    public GenerationOptions ToOptions() => new()
    {
        Prompt = Prompt,
        NegativePrompt = NegativePrompt,
        StyleKey = StyleKey,
        Resolution = Resolution,
        GuidanceScale = GuidanceScale,
        Seed = Seed,
        RemoveBackground = RemoveBackground,
    };
}
