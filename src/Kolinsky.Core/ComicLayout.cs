namespace Kolinsky.Core;

public readonly record struct ComicRect(double X, double Y, double Width, double Height);

/// <summary>Where one scene goes on the page: its frame, and the picture and the text inside it.</summary>
public sealed record ComicPanel(ComicRect Frame, ComicRect Picture, ComicRect Caption);

public sealed record ComicPage(double Width, double Height, IReadOnlyList<ComicPanel> Panels);

/// <summary>
/// Lays scenes out on one comic page, two in a row. With an odd number the first scene opens the story
/// across the whole page, so no row is left half empty.
/// </summary>
public static class ComicLayout
{
    public const double PageWidth = 1440;
    public const double Margin = 48;
    public const double Gap = 28;

    private const double FullWidth = PageWidth - 2 * Margin;
    private const double HalfWidth = (FullWidth - Gap) / 2;

    public static bool IsWide(int index, int count) => count <= 2 || (count % 2 == 1 && index == 0);

    /// <summary>The image size to ask for, so the picture fills its place without being cut.</summary>
    public static string ResolutionFor(int index, int count) => IsWide(index, count) ? "768x512" : "768x768";

    /// <param name="count">How many scenes there are.</param>
    /// <param name="rightToLeft">Arabic comics are read from the right, so the first of two scenes goes there.</param>
    /// <param name="titleHeight">Room for the title, or 0 without one.</param>
    /// <param name="captionHeight">Height of a scene's text when it is given this much width.</param>
    public static ComicPage Arrange(int count, bool rightToLeft, double titleHeight, Func<int, double, double> captionHeight)
    {
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
        var panels = new ComicPanel[count];
        var y = Margin + (titleHeight > 0 ? titleHeight + Gap : 0);

        for (var i = 0; i < count;)
        {
            var row = IsWide(i, count) ? new[] { i } : new[] { i, i + 1 };
            var width = row.Length == 1 ? FullWidth : HalfWidth;
            var pictureHeight = row.Length == 1 ? width * 512 / 768 : width;
            // Both frames in a row end at the same line, even when one has more text.
            var textHeight = row.Max(index => captionHeight(index, width));

            for (var column = 0; column < row.Length; column++)
            {
                var place = rightToLeft ? row.Length - 1 - column : column;
                var x = Margin + place * (width + Gap);
                panels[row[column]] = new ComicPanel(
                    new ComicRect(x, y, width, pictureHeight + textHeight),
                    new ComicRect(x, y, width, pictureHeight),
                    new ComicRect(x, y + pictureHeight, width, textHeight));
            }
            y += pictureHeight + textHeight + Gap;
            i += row.Length;
        }
        return new ComicPage(PageWidth, Math.Ceiling(y - Gap + Margin), panels);
    }
}
