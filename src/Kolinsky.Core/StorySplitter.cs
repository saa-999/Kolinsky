namespace Kolinsky.Core;

/// <summary>
/// Cuts a short story into scenes for a comic. It works on the text alone, on this computer, so the
/// same story always gives the same scenes. Handles Arabic and English.
/// </summary>
public static class StorySplitter
{
    /// <summary>Most scenes one comic can have.</summary>
    public const int MaxScenes = 8;
    public const int MaxStoryLength = 2400;

    // Without full stops, a piece longer than this is worth cutting at a comma or a word like "then".
    private const int LongPiece = 80;
    private const int ShortestPiece = 12;

    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "mr", "mrs", "ms", "dr", "st", "prof", "sr", "jr", "vs", "no",
    };

    // A new event often starts with one of these, which helps with stories written without punctuation.
    private static readonly string[] Connectives =
    {
        "ثم", "وثم", "بعدين", "وبعدين", "بعدها", "وبعدها", "فجأة", "وفجأة", "فجاة", "وفجاة", "وبعد", "ولما",
        "then", "suddenly", "later", "afterwards", "finally",
    };

    private sealed record Piece(string Text, bool EndsParagraph);

    /// <param name="story">The story as typed.</param>
    /// <param name="count">How many scenes to make, or null to choose by the story's length.</param>
    /// <returns>The scenes in order. Fewer than asked when the story has too few places to cut.</returns>
    public static IReadOnlyList<string> Split(string? story, int? count = null)
    {
        if (count is < 1 or > MaxScenes) throw new ArgumentOutOfRangeException(nameof(count));
        var pieces = Sentences(story ?? "");
        if (pieces.Count == 0) return Array.Empty<string>();

        var target = count ?? AutoCount(pieces);
        while (pieces.Count < target && CutLongest(pieces)) { }
        return Group(pieces, Math.Min(target, pieces.Count));
    }

    private static int AutoCount(List<Piece> pieces)
    {
        if (pieces.Count > 12) return MaxScenes;
        if (pieces.Count > 6) return 6;
        var byLength = Math.Clamp(pieces.Sum(p => p.Text.Length) / LongPiece, 1, 6);
        return Math.Max(pieces.Count, byLength);
    }

    private static List<Piece> Sentences(string story)
    {
        var pieces = new List<Piece>();
        foreach (var line in story.ReplaceLineEndings("\n").Split('\n'))
        {
            var start = 0;
            var before = pieces.Count;
            for (var i = 0; i < line.Length; i++)
            {
                if (!IsEnd(line, i, out var next)) continue;
                AddPiece(line[start..next]);
                start = next;
                i = next - 1;
            }
            AddPiece(line[start..]);
            if (pieces.Count > before) pieces[^1] = pieces[^1] with { EndsParagraph = true };
        }
        return pieces;

        void AddPiece(string text)
        {
            text = text.Trim();
            if (text.Any(char.IsLetterOrDigit)) pieces.Add(new Piece(text, false));
        }
    }

    /// <summary>True when a sentence ends at <paramref name="i"/>. <paramref name="next"/> is where the next one starts.</summary>
    private static bool IsEnd(string line, int i, out int next)
    {
        next = i + 1;
        if (!IsStop(line[i])) return false;

        while (next < line.Length && IsStop(line[next])) next++;
        var stops = line[i..next];
        var quoted = false;
        while (next < line.Length && "\"'”’»)]".Contains(line[next])) { quoted = true; next++; }
        if (next >= line.Length) return true;

        if (!char.IsWhiteSpace(line[next])) return false; // 3.5, example.com
        var following = line[next..].TrimStart();
        if (following.Length == 0) return true;

        if (char.IsLower(following[0])) return false; // "Help!" he shouted
        // Arabic has no capitals, so after a closing quote there is no telling whether the sentence goes on.
        if (quoted && TextDirection.IsArabic(following[0])) return false;
        if (stops is "…" || (stops.Length > 1 && stops.All(c => c == '.')))
            return char.IsUpper(following[0]); // a pause, not an end, unless a new sentence clearly starts
        if (stops == ".")
        {
            var wordStart = i;
            while (wordStart > 0 && char.IsLetter(line[wordStart - 1])) wordStart--;
            var word = line[wordStart..i];
            // "Dr. Sara", "J. Smith", "د. سارة"
            if (Abbreviations.Contains(word) || (word.Length == 1 && word != "I")) return false;
        }
        return true;
    }

    private static bool IsStop(char c) => c is '.' or '!' or '?' or '؟' or '…' or '۔';

    /// <summary>Cuts the longest piece that has a good place to cut, as near its middle as possible.</summary>
    private static bool CutLongest(List<Piece> pieces)
    {
        foreach (var index in Enumerable.Range(0, pieces.Count).OrderByDescending(i => pieces[i].Text.Length))
        {
            var piece = pieces[index];
            var at = BestCut(piece.Text);
            if (at < 0) continue;
            pieces[index] = new Piece(piece.Text[..at].Trim().TrimEnd('،', ',', '؛', ';', ':'), false);
            pieces.Insert(index + 1, new Piece(piece.Text[at..].Trim(), piece.EndsParagraph));
            return true;
        }
        return false;
    }

    private static int BestCut(string text)
    {
        var best = -1;
        for (var i = ShortestPiece; i <= text.Length - ShortestPiece; i++)
        {
            if (!char.IsWhiteSpace(text[i - 1]) || char.IsWhiteSpace(text[i])) continue;
            var afterComma = i >= 2 && text[i - 2] is '،' or ',' or '؛' or ';' or ':';
            if (!afterComma && !StartsWithConnective(text[i..])) continue;
            if (best < 0 || Math.Abs(i - text.Length / 2) < Math.Abs(best - text.Length / 2)) best = i;
        }
        return best;
    }

    private static bool StartsWithConnective(string text)
    {
        var end = text.IndexOf(' ');
        var word = (end < 0 ? text : text[..end]).TrimEnd('،', ',');
        return Connectives.Contains(word, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Joins neighbouring pieces into <paramref name="count"/> scenes of about the same length, preferring
    /// to keep a paragraph's end at a scene's end.
    /// </summary>
    private static List<string> Group(List<Piece> pieces, int count)
    {
        var n = pieces.Count;
        var lengthBefore = new int[n + 1];
        for (var i = 0; i < n; i++) lengthBefore[i + 1] = lengthBefore[i] + pieces[i].Text.Length;
        var fair = (double)lengthBefore[n] / count;

        // cost[k, j]: the best way to put the first j pieces into k scenes
        var cost = new double[count + 1, n + 1];
        var from = new int[count + 1, n + 1];
        for (var k = 0; k <= count; k++)
            for (var j = 0; j <= n; j++)
                cost[k, j] = double.PositiveInfinity;
        cost[0, 0] = 0;
        for (var k = 1; k <= count; k++)
            for (var j = k; j <= n; j++)
                for (var i = k - 1; i < j; i++)
                {
                    var off = (lengthBefore[j] - lengthBefore[i] - fair) / fair;
                    var crossed = Enumerable.Range(i, j - i - 1).Count(p => pieces[p].EndsParagraph);
                    var total = cost[k - 1, i] + off * off + crossed * 0.5;
                    if (total < cost[k, j]) { cost[k, j] = total; from[k, j] = i; }
                }

        var scenes = new List<string>();
        for (int k = count, j = n; k > 0; j = from[k, j], k--)
            scenes.Insert(0, string.Join(" ", pieces.GetRange(from[k, j], j - from[k, j]).Select(p => p.Text)));
        return scenes;
    }
}
