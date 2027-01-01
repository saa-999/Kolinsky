namespace Kolinsky.Core;

/// <summary>
/// Turns one scene of a comic into a request for the image page. The page remembers nothing between
/// images, so everything that should stay the same is sent again with every scene: who the characters
/// are, the style and the seed.
/// </summary>
public static class ComicRequest
{
    // The app puts the text and the frames in itself.
    private const string ExtraNegative = "speech bubbles, letters, comic page, several panels, collage, frame";

    private static readonly char[] Ends = { ' ', '.', ',', '،', '!', '?', '؟', '…' };

    public static GenerationOptions For(string description, string characters, string styleKey, string resolution, long? seed)
    {
        var prompt = description.Trim();
        var who = characters.Trim();
        if (who.Length > 0 && prompt.Length > 0) prompt = $"{prompt.TrimEnd(Ends)}. {who}";
        return new GenerationOptions
        {
            Prompt = prompt,
            NegativePrompt = $"{GenerationOptions.DefaultNegativePrompt}, {ExtraNegative}",
            StyleKey = styleKey,
            Resolution = resolution,
            Seed = seed,
        };
    }
}
