namespace Kolinsky.Core;

/// <summary>
/// The text the "Improve description" button copies. The user pastes it into an AI chat, which
/// answers with a detailed English description for the image page.
/// </summary>
public static class DescriptionRequest
{
    /// <summary>Wraps an idea, in any language, in a ready request.</summary>
    public static string For(string idea)
    {
        if (string.IsNullOrWhiteSpace(idea)) throw new ArgumentException("The idea is empty.", nameof(idea));
        // The style comes from the Style box, so the answer must not bring a second one.
        return $"""
            Turn the idea below into a description for an AI image generator.

            - Write it in English, whatever language the idea is in.
            - One paragraph of 40 to 80 words.
            - Keep everything the idea asks for, and don't change its meaning.
            - Add fitting details: the subject, the place, the light, the colors and the point of view.
            - Don't add an art style unless the idea names one.
            - Answer with the description only. No title, no quotes, no notes.

            Idea: {idea.Trim()}
            """.ReplaceLineEndings("\r\n");
    }
}
