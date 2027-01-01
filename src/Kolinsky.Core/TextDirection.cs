namespace Kolinsky.Core;

/// <summary>Tells Arabic text from left-to-right text.</summary>
public static class TextDirection
{
    public static bool IsArabic(char c) =>
        c is (>= '\u0600' and <= '\u06FF') or (>= '\u0750' and <= '\u077F') or (>= '\u08A0' and <= '\u08FF')
          or (>= '\uFB50' and <= '\uFDFF') or (>= '\uFE70' and <= '\uFEFF');

    /// <summary>True when more of the letters are Arabic than not, so one foreign name doesn't flip a text.</summary>
    public static bool IsRightToLeft(string? text)
    {
        var letters = (text ?? "").Where(char.IsLetter).ToList();
        return letters.Count(IsArabic) * 2 > letters.Count;
    }
}
