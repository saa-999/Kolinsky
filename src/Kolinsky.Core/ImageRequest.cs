namespace Kolinsky.Core;

/// <summary>
/// The arguments of the MCP <c>generate_image</c> tool. Every field except the prompt is optional,
/// and missing ones take the same defaults as the window.
/// </summary>
public sealed class ImageRequest
{
    public string Prompt { get; set; } = "";
    public string? NegativePrompt { get; set; }
    public string? Style { get; set; }
    public string? Size { get; set; }
    public double? Guidance { get; set; }
    public long? Seed { get; set; }
    public bool TransparentBackground { get; set; }

    /// <summary>
    /// Turns the request into options. Returns null and a list of English error messages
    /// when something is wrong.
    /// </summary>
    public GenerationOptions? ToOptions(out IReadOnlyList<string> errors)
    {
        var list = new List<string>();

        var style = StylePresets.NoneKey;
        if (!string.IsNullOrWhiteSpace(Style))
        {
            var match = StylePresets.All.FirstOrDefault(p =>
                string.Equals(p.Key, Style.Trim(), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.NameEn, Style.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == null)
                list.Add($"Unknown style \"{Style}\". Use one of: {string.Join(", ", StylePresets.All.Select(p => p.Key))}.");
            else
                style = match.Key;
        }

        var options = new GenerationOptions
        {
            Prompt = (Prompt ?? "").Trim(),
            NegativePrompt = NegativePrompt == null ? GenerationOptions.DefaultNegativePrompt : NegativePrompt.Trim(),
            StyleKey = style,
            Resolution = string.IsNullOrWhiteSpace(Size) ? "512x768" : Size.Trim().ToLowerInvariant().Replace('×', 'x'),
            GuidanceScale = Guidance ?? GenerationOptions.DefaultGuidance,
            Seed = Seed,
            RemoveBackground = TransparentBackground,
        };

        foreach (var key in options.Validate())
            list.Add(Describe(key));

        errors = list;
        return list.Count == 0 ? options : null;
    }

    /// <summary>English text for the error keys of <see cref="GenerationOptions.Validate"/>.</summary>
    public static string Describe(string errorKey) => errorKey switch
    {
        "prompt_required" => "The prompt is empty. Describe the image you want.",
        "prompt_too_long" => $"The prompt is longer than {GenerationOptions.MaxPromptLength} characters.",
        "bad_resolution" => $"The size must be one of: {string.Join(", ", GenerationOptions.Resolutions)}.",
        "bad_guidance" => $"Guidance must be between {GenerationOptions.MinGuidance} and {GenerationOptions.MaxGuidance}.",
        "bad_seed" => "The seed must be a whole number of 0 or more.",
        _ => errorKey,
    };
}
