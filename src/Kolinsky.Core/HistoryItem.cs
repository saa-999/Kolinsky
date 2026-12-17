namespace Kolinsky.Core;

public sealed class HistoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public string Prompt { get; set; } = "";
    public string NegativePrompt { get; set; } = "";
    public string StyleKey { get; set; } = StylePresets.NoneKey;
    public string Resolution { get; set; } = "";
    public double GuidanceScale { get; set; }
    public long? Seed { get; set; }
    public bool RemoveBackground { get; set; }

    /// <summary>The image's hosted address, when the page gave one.</summary>
    public string? RemoteUrl { get; set; }

    /// <summary>File name inside the history folder.</summary>
    public string FileName { get; set; } = "";

    public static HistoryItem From(GenerationOptions o, GenerationResult r, string fileName) => new()
    {
        Prompt = o.Prompt,
        NegativePrompt = o.NegativePrompt,
        StyleKey = o.StyleKey,
        Resolution = o.Resolution,
        GuidanceScale = o.GuidanceScale,
        Seed = r.Seed ?? o.Seed,
        RemoveBackground = o.RemoveBackground,
        RemoteUrl = r.Url,
        FileName = fileName,
    };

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
