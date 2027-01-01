using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public class StorySplitterTests
{
    [Fact]
    public void Each_sentence_of_a_short_story_is_a_scene()
    {
        var scenes = StorySplitter.Split("A fox lost his hat. He searched the forest! An owl had it. They became friends.");
        Assert.Equal(new[] { "A fox lost his hat.", "He searched the forest!", "An owl had it.", "They became friends." }, scenes);
    }

    [Fact]
    public void Arabic_sentences_are_split_too()
    {
        var scenes = StorySplitter.Split("كان سالم يحب البحر. وين راح القارب؟ رجع سالم للبيت.");
        Assert.Equal(new[] { "كان سالم يحب البحر.", "وين راح القارب؟", "رجع سالم للبيت." }, scenes);
    }

    [Theory]
    [InlineData("Dr. Sara opened the door at 3.5 meters.")]
    [InlineData("\"Help!\" he shouted from the roof.")]
    [InlineData("He waited... then he left.")]
    [InlineData("دخلت د. سارة الغرفة.")]
    [InlineData("\"النجدة!\" صرخ الولد.")]
    public void A_mark_inside_a_sentence_does_not_end_it(string sentence) =>
        Assert.Equal(new[] { sentence }, StorySplitter.Split(sentence));

    [Fact]
    public void A_new_line_ends_a_scene_without_a_full_stop() =>
        Assert.Equal(new[] { "سالم في البيت", "سالم في البحر" }, StorySplitter.Split("سالم في البيت\r\n\r\nسالم في البحر"));

    [Fact]
    public void A_story_without_full_stops_is_cut_where_something_new_happens()
    {
        var scenes = StorySplitter.Split("سالم راح البحر يلعب مع قطته ثم ركب القارب وراح يدور على الكنز القديم فجأة هبت عاصفة قوية وضاع عليه الطريق", 3);
        Assert.Equal(3, scenes.Count);
        Assert.StartsWith("ثم", scenes[1]);
        Assert.StartsWith("فجأة", scenes[2]);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(8)]
    public void Gives_the_number_of_scenes_asked_for_and_loses_no_words(int count)
    {
        var story = string.Join(" ", Enumerable.Range(1, 15).Select(i => $"Sentence number {i} is here."));
        var scenes = StorySplitter.Split(story, count);
        Assert.Equal(count, scenes.Count);
        Assert.Equal(story, string.Join(" ", scenes));
    }

    [Fact]
    public void A_long_story_stays_within_the_limit() =>
        Assert.Equal(StorySplitter.MaxScenes,
            StorySplitter.Split(string.Join(" ", Enumerable.Repeat("The ship sailed on.", 60))).Count);

    [Fact]
    public void Gives_fewer_scenes_when_there_is_nowhere_to_cut() =>
        Assert.Single(StorySplitter.Split("A cat sleeps on a warm roof", 6));

    [Fact]
    public void A_scene_ends_at_a_paragraph_when_it_can()
    {
        var scenes = StorySplitter.Split("One is here. Two is here.\nThree is here. Four is here. Five is here.", 2);
        Assert.Equal("One is here. Two is here.", scenes[0]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ... \n")]
    public void Nothing_to_tell_gives_no_scenes(string? story) => Assert.Empty(StorySplitter.Split(story));

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Rejects_a_count_outside_the_limit(int count) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => StorySplitter.Split("A. B.", count));
}

public class ComicLayoutTests
{
    private static ComicPage Arrange(int count, bool rightToLeft = false, double caption = 60) =>
        ComicLayout.Arrange(count, rightToLeft, 0, (_, _) => caption);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(8)]
    public void Scenes_stay_on_the_page_and_never_overlap(int count)
    {
        var page = Arrange(count);
        Assert.Equal(count, page.Panels.Count);
        Assert.All(page.Panels, p =>
        {
            Assert.True(p.Frame.X >= ComicLayout.Margin - 0.01 && p.Frame.X + p.Frame.Width <= page.Width - ComicLayout.Margin + 0.01);
            Assert.True(p.Frame.Y + p.Frame.Height <= page.Height - ComicLayout.Margin + 1);
        });
        foreach (var a in page.Panels)
            foreach (var b in page.Panels)
                if (a != b)
                    Assert.True(a.Frame.X + a.Frame.Width < b.Frame.X || b.Frame.X + b.Frame.Width < a.Frame.X ||
                                a.Frame.Y + a.Frame.Height < b.Frame.Y || b.Frame.Y + b.Frame.Height < a.Frame.Y);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void Pictures_keep_the_shape_that_is_asked_for(int count)
    {
        var page = Arrange(count);
        for (var i = 0; i < count; i++)
        {
            var size = ComicLayout.ResolutionFor(i, count).Split('x').Select(double.Parse).ToArray();
            Assert.Contains(ComicLayout.ResolutionFor(i, count), GenerationOptions.Resolutions);
            Assert.Equal(size[0] / size[1], page.Panels[i].Picture.Width / page.Panels[i].Picture.Height, 3);
        }
    }

    [Fact]
    public void Arabic_comics_start_on_the_right()
    {
        Assert.True(Arrange(4).Panels[0].Frame.X < Arrange(4).Panels[1].Frame.X);
        Assert.True(Arrange(4, rightToLeft: true).Panels[0].Frame.X > Arrange(4, rightToLeft: true).Panels[1].Frame.X);
    }

    [Fact]
    public void Both_scenes_in_a_row_end_at_the_same_line()
    {
        var page = ComicLayout.Arrange(2 + 2, false, 0, (i, _) => i == 0 ? 200 : 40);
        Assert.Equal(page.Panels[0].Frame.Height, page.Panels[1].Frame.Height);
        Assert.Equal(200, page.Panels[1].Caption.Height);
    }
}

public class ComicRequestTests
{
    [Fact]
    public void Every_scene_carries_the_characters_the_style_and_the_seed()
    {
        var o = ComicRequest.For("Salem finds a map!", "Salem is a boy with a red shirt", StylePresets.Comic.Key, "768x768", 42);
        Assert.StartsWith("Salem finds a map. Salem is a boy with a red shirt, comic book illustration", o.EffectivePrompt);
        Assert.Equal(42, o.Seed);
        Assert.Contains("speech bubbles", o.NegativePrompt);
        Assert.Empty(o.Validate());
    }

    [Fact]
    public void The_usual_styles_work_too()
    {
        var o = ComicRequest.For("A cat", "", "anime", "768x512", null);
        Assert.Equal("A cat", o.Prompt);
        Assert.Equal("anime", o.StyleKey);
        Assert.DoesNotContain("comic", o.EffectivePrompt);
    }

    [Fact]
    public void The_comic_style_is_only_for_the_comic_window() =>
        Assert.DoesNotContain(StylePresets.Comic, StylePresets.All);

    [Theory]
    [InlineData("سالم والكنز", true)]
    [InlineData("سالم لعب مع Max في البحر", true)]
    [InlineData("The story of سالم", false)]
    [InlineData("123", false)]
    public void Direction_follows_most_of_the_letters(string text, bool rightToLeft) =>
        Assert.Equal(rightToLeft, TextDirection.IsRightToLeft(text));
}
