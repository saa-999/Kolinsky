using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;

namespace Kolinsky.Core;

/// <summary>
/// Everything the image page accepts for one image.
/// </summary>
public sealed class GenerationOptions
{
    public const string DefaultNegativePrompt = "NSFW, nudity, blurry, low quality, text, watermark";
    public const int MaxPromptLength = 1500;
    public const double MinGuidance = 1;
    public const double MaxGuidance = 30;
    public const double DefaultGuidance = 7;

    /// <summary>Most images one click of Generate can make.</summary>
    public const int MaxBatch = 4;

    public static readonly IReadOnlyList<string> Resolutions = new[]
    {
        "512x512", "512x768", "768x512", "768x768",
    };

    public string Prompt { get; set; } = "";
    public string NegativePrompt { get; set; } = DefaultNegativePrompt;
    public string Resolution { get; set; } = "512x768";
    public double GuidanceScale { get; set; } = DefaultGuidance;

    /// <summary>Null means "let the page pick a random seed".</summary>
    public long? Seed { get; set; }

    public bool RemoveBackground { get; set; }

    /// <summary>Optional style preset key (see <see cref="StylePresets"/>).</summary>
    public string StyleKey { get; set; } = StylePresets.NoneKey;

    /// <summary>
    /// English translations of the two texts, filled in just before the image is made. The image page
    /// gets these; the history and the form keep what the user wrote. Null when nothing was translated.
    /// </summary>
    [JsonIgnore] public string? EnglishPrompt { get; set; }
    [JsonIgnore] public string? EnglishNegativePrompt { get; set; }

    public GenerationOptions Clone() => (GenerationOptions)MemberwiseClone();

    /// <summary>
    /// The options for image number <paramref name="index"/> (from 0) of a batch. With a fixed seed every
    /// image would come out the same, so each one after the first takes the next seed. A random seed stays random.
    /// </summary>
    public GenerationOptions ForBatchIndex(int index)
    {
        if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
        var copy = Clone();
        if (Seed is long seed && index > 0)
            copy.Seed = seed > long.MaxValue - index ? index - 1 : seed + index;
        return copy;
    }

    /// <summary>Returns a list of problems. Empty means the options are valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Prompt))
            errors.Add("prompt_required");
        else if (Prompt.Length > MaxPromptLength)
            errors.Add("prompt_too_long");
        if (!Resolutions.Contains(Resolution))
            errors.Add("bad_resolution");
        if (double.IsNaN(GuidanceScale) || GuidanceScale < MinGuidance || GuidanceScale > MaxGuidance)
            errors.Add("bad_guidance");
        if (Seed is < 0)
            errors.Add("bad_seed");
        return errors;
    }

    /// <summary>The prompt that is actually sent: in English when it was translated, with the style text added.</summary>
    public string EffectivePrompt => StylePresets.Apply((EnglishPrompt ?? Prompt).Trim(), StyleKey);

    /// <summary>
    /// Query parameters in the order the page documents them. Always asks for JSON
    /// and tags the call with <paramref name="requestId"/> so the answer can be matched.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> ToQueryParameters(string requestId)
    {
        if (string.IsNullOrWhiteSpace(requestId))
            throw new ArgumentException("Request id is required.", nameof(requestId));

        var list = new List<KeyValuePair<string, string>>
        {
            new("prompt", EffectivePrompt),
            new("format", "json"),
            new("id", requestId),
            new("resolution", Resolution),
            new("guidanceScale", GuidanceScale.ToString("0.##", CultureInfo.InvariantCulture)),
        };
        var negative = (EnglishNegativePrompt ?? NegativePrompt ?? "").Trim();
        if (negative.Length > 0)
            list.Add(new("negativePrompt", negative));
        if (Seed is long seed)
            list.Add(new("seed", seed.ToString(CultureInfo.InvariantCulture)));
        if (RemoveBackground)
            list.Add(new("removeBackground", "true"));
        return list;
    }

    public string ToQueryString(string requestId)
    {
        var sb = new StringBuilder();
        foreach (var (key, value) in ToQueryParameters(requestId))
        {
            if (sb.Length > 0) sb.Append('&');
            sb.Append(Uri.EscapeDataString(key)).Append('=').Append(Uri.EscapeDataString(value));
        }
        return sb.ToString();
    }

    public Uri ToPageUri(string requestId) =>
        new($"{PerchanceEndpoint.PageUrl}?{ToQueryString(requestId)}");
}
