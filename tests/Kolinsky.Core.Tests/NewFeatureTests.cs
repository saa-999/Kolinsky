using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public sealed class BatchAndSearchTests
{
    [Fact]
    public void Batch_keeps_a_random_seed_random()
    {
        var o = new GenerationOptions { Prompt = "x", Seed = null };
        Assert.All(Enumerable.Range(0, GenerationOptions.MaxBatch), i => Assert.Null(o.ForBatchIndex(i).Seed));
    }

    [Fact]
    public void Batch_with_a_fixed_seed_counts_up_from_it()
    {
        var o = new GenerationOptions { Prompt = "x", Seed = 100 };
        Assert.Equal(new long?[] { 100, 101, 102, 103 }, Enumerable.Range(0, 4).Select(i => o.ForBatchIndex(i).Seed));
        Assert.Equal(100, o.Seed); // the original is not changed
    }

    [Fact]
    public void Batch_seed_does_not_overflow()
    {
        var o = new GenerationOptions { Prompt = "x", Seed = long.MaxValue };
        Assert.True(o.ForBatchIndex(2).Seed >= 0);
    }

    [Fact]
    public void Batch_index_must_not_be_negative() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new GenerationOptions().ForBatchIndex(-1));

    private static HistoryItem Item(string prompt, string style = StylePresets.NoneKey, long? seed = null) =>
        new() { Prompt = prompt, StyleKey = style, Resolution = "512x768", Seed = seed };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_search_matches_everything(string? query) => Assert.True(Item("a cat").Matches(query));

    [Fact]
    public void Search_needs_every_word_and_ignores_case()
    {
        var item = Item("A red Fox sleeping in snow");
        Assert.True(item.Matches("fox SNOW"));
        Assert.True(item.Matches("  red   fox "));
        Assert.False(item.Matches("fox desert"));
    }

    [Fact]
    public void Search_finds_style_names_in_both_languages_and_the_seed()
    {
        var item = Item("castle", "anime", 4242);
        Assert.True(item.Matches("anime"));
        Assert.True(item.Matches("أنمي"));
        Assert.True(item.Matches("4242"));
    }

    [Fact]
    public void Search_does_not_match_the_words_of_no_style() =>
        Assert.False(Item("castle").Matches("style"));
}

public sealed class SettingsAndEndpointTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kolinsky-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Nulls_in_a_hand_edited_settings_file_are_replaced()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "settings.json");
        File.WriteAllText(path, """
            { "SettingsVersion": 2, "BatchCount": 99,
              "LastOptions": { "Prompt": null, "NegativePrompt": null, "StyleKey": null, "Resolution": null, "Seed": -5 } }
            """);

        var s = AppSettings.Load(path);

        Assert.Equal("", s.LastOptions.Prompt);
        Assert.Equal(GenerationOptions.DefaultNegativePrompt, s.LastOptions.NegativePrompt);
        Assert.Equal(StylePresets.NoneKey, s.LastOptions.StyleKey);
        Assert.Equal("512x768", s.LastOptions.Resolution);
        Assert.Null(s.LastOptions.Seed);
        Assert.Equal(GenerationOptions.MaxBatch, s.BatchCount);
        Assert.Equal("", s.LastOptions.EffectivePrompt);
    }

    [Fact]
    public void Mcp_waits_longer_than_the_apps_own_limit()
    {
        var s = new AppSettings { TimeoutSeconds = 600 };
        s.Normalize();
        Assert.True(s.McpWaitTime > TimeSpan.FromSeconds(600));
    }

    [Theory]
    [InlineData("perchance.org", true)]
    [InlineData("PERCHANCE.ORG", true)]
    [InlineData("www.perchance.org", true)]
    [InlineData("notperchance.org", false)]
    [InlineData("perchance.org.evil.com", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Perchance_host_check(string? host, bool expected) =>
        Assert.Equal(expected, PerchanceEndpoint.IsPerchanceHost(host));
}
