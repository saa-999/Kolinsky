namespace Kolinsky.Core;

/// <summary>
/// The page has no "style" setting, so a style is extra words added to the end of the prompt.
/// </summary>
public static class StylePresets
{
    public const string NoneKey = "none";

    public sealed record Preset(string Key, string NameEn, string NameAr, string Suffix);

    public static readonly IReadOnlyList<Preset> All = new[]
    {
        new Preset(NoneKey, "No style", "بدون ستايل", ""),
        new Preset("photo", "Photo", "صورة واقعية", "realistic photo, natural lighting, sharp focus, high detail"),
        new Preset("cinematic", "Cinematic", "سينمائي", "cinematic shot, dramatic lighting, film grain, wide angle"),
        new Preset("anime", "Anime", "أنمي", "anime style, clean line art, vibrant colors"),
        new Preset("digital", "Digital art", "رسم رقمي", "digital painting, concept art, highly detailed"),
        new Preset("oil", "Oil painting", "رسم زيتي", "oil painting, visible brush strokes, classic art"),
        new Preset("watercolor", "Watercolor", "ألوان مائية", "watercolor painting, soft edges, paper texture"),
        new Preset("pixel", "Pixel art", "بكسل آرت", "pixel art, 16-bit, retro game style"),
        new Preset("3d", "3D render", "مجسّم 3D", "3D render, soft shadows, octane render, studio lighting"),
        new Preset("sketch", "Pencil sketch", "رسم بالرصاص", "pencil sketch, graphite, hand drawn, black and white"),
        new Preset("logo", "Flat icon", "أيقونة مسطحة", "flat vector icon, simple shapes, minimal, centered"),
    };

    /// <summary>The comic window's own style. It isn't in <see cref="All"/>, so the main window doesn't list it.</summary>
    public static readonly Preset Comic = new("comic", "Comic drawing", "رسم كوميك",
        "comic book illustration, bold ink outlines, flat colors, one single scene");

    public static Preset Find(string? key) =>
        All.Append(Comic).FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)) ?? All[0];

    public static string Apply(string prompt, string? key)
    {
        var suffix = Find(key).Suffix;
        if (suffix.Length == 0) return prompt;
        if (prompt.Length == 0) return suffix;
        return prompt.TrimEnd(' ', ',', '.') + ", " + suffix;
    }
}
