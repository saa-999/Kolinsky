using System.Text.Json;
using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class ArabicDescriptionTests
{
    [Theory]
    [InlineData("قطة سوداء", true)]
    [InlineData("قطة cyberpunk", true)]
    [InlineData("a cat, خلفية سوداء", true)]
    [InlineData("a black cat", false)]
    [InlineData("2077", false)]
    [InlineData("ـــ ، ؟", false)]
    [InlineData("گربه سیاه روی بام", false)] // Persian
    [InlineData("ایک کالی بلی", false)]      // Urdu
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_arabic_is_translated(string? text, bool expected) =>
        Assert.Equal(expected, ArabicText.IsArabic(text));

    [Theory]
    [InlineData("قِطَّةٌ سَوْداءُ", "قطة سوداء")]
    [InlineData("قطـــة", "قطة")]
    [InlineData("\u200Fقطة\u200F", "قطة")]
    [InlineData("بسة بيضا في السما", "قطة بيضاء في السماء")]
    [InlineData("السيارة الحمرا والطيارة", "السيارة الحمراء والطائرة")]
    [InlineData("رجل بالشماغ وعقال", "رجل مع shemagh و agal")]
    [InlineData("فارس على حصان أسود.\nخلفه جبال", "فارس على حصان أسود.\nخلفه جبال")]
    public void Prepares_words_the_translator_stumbles_on(string text, string expected) =>
        Assert.Equal(expected, ArabicText.Prepare(text));

    [Theory]
    [InlineData("رجل يلبس ثوب أبيض", "رجل يلبس thobe أبيض")]
    [InlineData("امرأة تلبس ثوب أبيض", "امرأة تلبس ثوب أبيض")]
    [InlineData("ثوب زفاف", "ثوب زفاف")]
    [InlineData("رجل وامرأة بثوب أبيض", "رجل وامرأة بثوب أبيض")]
    public void A_thobe_is_only_for_men(string text, string expected) =>
        Assert.Equal(expected, ArabicText.Prepare(text));

    [Theory]
    [InlineData("أبي صورة قطة", "صورة قطة")]
    [InlineData("ابغى لي صوره قطة", "صوره قطة")]
    [InlineData("أبي وأمي في حديقة", "أبي وأمي في حديقة")] // "my father", not "I want"
    public void The_wish_in_front_is_dropped(string text, string expected) =>
        Assert.Equal(expected, ArabicText.Prepare(text));

    private static GenerationOptions Translated() => new()
    {
        Prompt = "قطة سوداء",
        NegativePrompt = "ضبابي",
        EnglishPrompt = "Black cat.",
        EnglishNegativePrompt = "Blurry",
        StyleKey = "anime",
    };

    [Fact]
    public void The_page_gets_the_english_texts()
    {
        var query = Translated().ToQueryParameters("id").ToDictionary(p => p.Key, p => p.Value);
        Assert.StartsWith("Black cat, anime style", query["prompt"]);
        Assert.Equal("Blurry", query["negativePrompt"]);
    }

    [Fact]
    public void Without_a_translation_the_page_gets_what_was_written()
    {
        var options = new GenerationOptions { Prompt = "a cat", NegativePrompt = "blurry" };
        var query = options.ToQueryParameters("id").ToDictionary(p => p.Key, p => p.Value);
        Assert.Equal("a cat", query["prompt"]);
        Assert.Equal("blurry", query["negativePrompt"]);
    }

    [Fact]
    public void Every_image_of_a_batch_keeps_the_translation() =>
        Assert.Equal("Black cat.", Translated().ForBatchIndex(2).EnglishPrompt);

    [Fact]
    public void Saved_settings_dont_hold_a_translation() =>
        Assert.Null(JsonSerializer.Deserialize<GenerationOptions>(JsonSerializer.Serialize(Translated()))!.EnglishPrompt);

    [Fact]
    public void History_keeps_both_texts_and_finds_either()
    {
        var item = HistoryItem.From(Translated(), new GenerationResult(null, true, null, null, 5, null), "x.png");
        Assert.Equal("قطة سوداء", item.Prompt);
        Assert.Equal("Black cat.", item.EnglishPrompt);
        Assert.True(item.Matches("سوداء"));
        Assert.True(item.Matches("black"));
        // Back in the form the user sees their own words, and a new image translates them again.
        Assert.Equal("قطة سوداء", item.ToOptions().Prompt);
        Assert.Null(item.ToOptions().EnglishPrompt);
    }

    [Fact]
    public void Translation_is_on_for_settings_saved_before_it_existed() =>
        Assert.True(JsonSerializer.Deserialize<AppSettings>("""{ "SettingsVersion": 2 }""")!.TranslateArabic);
}
