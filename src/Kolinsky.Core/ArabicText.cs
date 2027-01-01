using System.Text;
using System.Text.RegularExpressions;

namespace Kolinsky.Core;

/// <summary>
/// Finds Arabic descriptions and gets them ready for the translator, which was trained on
/// news-style Arabic: it stumbles on vowel marks, on everyday Saudi words, and on names of clothes
/// and dishes that have no English word.
/// </summary>
public static partial class ArabicText
{
    // Everyday words and spellings, and the standard word the translator knows.
    private static readonly Dictionary<string, string> Standard = new()
    {
        ["بيضا"] = "بيضاء", ["سودا"] = "سوداء", ["حمرا"] = "حمراء", ["زرقا"] = "زرقاء",
        ["خضرا"] = "خضراء", ["صفرا"] = "صفراء", ["سما"] = "سماء", ["صحرا"] = "صحراء",
        ["مليان"] = "مليء", ["مليانة"] = "مليئة", ["مليانه"] = "مليئة",
        ["طاير"] = "طائر", ["طايرة"] = "طائرة", ["طايره"] = "طائرة", ["طيارة"] = "طائرة", ["طياره"] = "طائرة",
        ["زايد"] = "زائد", ["زايدة"] = "زائدة", ["زايده"] = "زائدة",
        ["بسة"] = "قطة", ["بسه"] = "قطة", ["بنوتة"] = "طفلة", ["بنوته"] = "طفلة",
        ["عيال"] = "أطفال", ["شايب"] = "عجوز", ["كورة"] = "كرة القدم", ["كوره"] = "كرة القدم", ["سيكل"] = "دراجة",
        ["كشتة"] = "رحلة تخييم", ["كشته"] = "رحلة تخييم", ["فنجال"] = "فنجان",
        ["ياكل"] = "يأكل", ["تاكل"] = "تأكل", ["يطالع"] = "ينظر إلى", ["تطالع"] = "تنظر إلى",
    };

    // Names the translator gets wrong but keeps when they are already in English letters.
    private static readonly Dictionary<string, string> Names = new()
    {
        ["شماغ"] = "shemagh", ["غترة"] = "ghutra", ["غتره"] = "ghutra", ["عقال"] = "agal", ["بشت"] = "bisht",
        ["عباية"] = "abaya", ["عبايه"] = "abaya", ["كبسة"] = "kabsa", ["كبسه"] = "kabsa", ["مندي"] = "mandi",
        ["دلة"] = "dallah", ["دله"] = "dallah",
    };

    // "ثوب" is a man's thobe or a woman's dress, so it depends on who is in the picture.
    private const string Thobe = "ثوب";
    private static readonly HashSet<string> Men =
        ["رجل", "رجال", "شاب", "شباب", "ولد", "أولاد", "شايب", "شيخ", "شماغ", "غترة", "غتره", "عقال", "بشت"];
    private static readonly HashSet<string> Women =
        ["امرأة", "امراة", "مرأة", "مراة", "بنت", "بنات", "بنوتة", "بنوته", "فتاة", "طفلة", "سيدة", "نساء", "حرمة", "عروس", "عروسة", "زفاف"];

    private static readonly string[] Articles = ["", "ال", "و", "وال", "ب", "بال"];

    /// <summary>
    /// True when the text has Arabic letters. Persian and Urdu share the alphabet but not the
    /// language, so text with letters that only their keyboards type is left alone.
    /// </summary>
    public static bool IsArabic(string? text) =>
        !string.IsNullOrEmpty(text) && Letter().IsMatch(text) && !PersianOrUrduLetter().IsMatch(text);

    /// <summary>The same description in words the translator handles well.</summary>
    public static string Prepare(string text)
    {
        text = Marks().Replace(text.Normalize(NormalizationForm.FormC), "");
        text = Request().Replace(text, "");

        var words = Word().Matches(text).Select(m => Split(m.Value).Word).ToHashSet();
        var thobe = words.Overlaps(Men) && !words.Overlaps(Women);

        return Word().Replace(text, m =>
        {
            var (article, word) = Split(m.Value);
            if (Standard.TryGetValue(word, out var standard)) return article + standard;
            var name = word == Thobe && thobe ? "thobe" : Names.GetValueOrDefault(word);
            if (name == null) return m.Value;
            // "the" means nothing in front of an English name, "and" and "with" do.
            return article.Replace("ال", "") switch
            {
                "و" => "و " + name,
                "ب" => "مع " + name,
                _ => name,
            };
        });
    }

    /// <summary>Takes "the", "and" and "with" off the front of a word when what is left is a word we know.</summary>
    private static (string Article, string Word) Split(string word)
    {
        foreach (var article in Articles)
        {
            if (!word.StartsWith(article, StringComparison.Ordinal)) continue;
            var rest = word[article.Length..];
            if (rest == Thobe || Standard.ContainsKey(rest) || Names.ContainsKey(rest) || Men.Contains(rest) || Women.Contains(rest))
                return (article, rest);
        }
        return ("", word);
    }

    [GeneratedRegex(@"[\u0620-\u063F\u0641-\u064A\uFB50-\uFDFF\uFE70-\uFEFC]")]
    private static partial Regex Letter();

    [GeneratedRegex(@"[\u0679\u0688\u0691\u06A9\u06BA\u06BE\u06C1\u06CC\u06D2]")]
    private static partial Regex PersianOrUrduLetter();

    [GeneratedRegex(@"[\u0621-\u063A\u0641-\u064A]+")]
    private static partial Regex Word();

    // Vowel marks, the letter stretcher, and invisible direction marks that come along with pasted text.
    [GeneratedRegex(@"[\u0640\u064B-\u065F\u0670\u200B-\u200F\u202A-\u202E\u2066-\u2069]")]
    private static partial Regex Marks();

    // "I want a picture of a cat" says "a picture of a cat". The image page doesn't need the wish.
    [GeneratedRegex(@"^\s*(?:[اأ]بي|[اأ]بغ[ىاي]|[اأ]ريد|ودي|سوي?|[اأ]?عطني)\s+(?:لي\s+)?(?=صور[ةه]\s)")]
    private static partial Regex Request();
}
