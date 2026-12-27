using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public sealed class FavoritesTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kolinsky-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private static HistoryItem Add(HistoryStore store, string prompt)
    {
        var item = store.Add(new GenerationOptions { Prompt = prompt },
            new GenerationResult("id", true, null, null, 5, null), new byte[] { 1 }, ".png");
        Thread.Sleep(5); // the list is sorted by time after a reload
        return item;
    }

    private static string[] Prompts(HistoryStore store) => store.Items.Select(i => i.Prompt).ToArray();

    [Fact]
    public void A_favorite_survives_a_reload()
    {
        var store = new HistoryStore(_dir);
        store.SetFavorite(Add(store, "a"), true);
        Add(store, "b");

        var again = new HistoryStore(_dir);
        again.Load();
        Assert.Equal(new[] { false, true }, again.Items.Select(i => i.IsFavorite));
    }

    [Fact]
    public void Favorites_are_not_trimmed_and_do_not_use_up_the_limit()
    {
        var store = new HistoryStore(_dir, maxItems: 2);
        var a = Add(store, "a");
        store.SetFavorite(a, true);
        var b = Add(store, "b");
        Add(store, "c");
        Add(store, "d");

        Assert.Equal(new[] { "d", "c", "a" }, Prompts(store));
        Assert.True(File.Exists(store.PathOf(a)));
        Assert.False(File.Exists(store.PathOf(b)));
    }

    [Fact]
    public void Unstarring_deletes_nothing_until_the_next_image()
    {
        var store = new HistoryStore(_dir, maxItems: 1);
        var a = Add(store, "a");
        store.SetFavorite(a, true);
        Add(store, "b");

        store.SetFavorite(a, false);
        Assert.Equal(new[] { "b", "a" }, Prompts(store));
        Assert.True(File.Exists(store.PathOf(a)));

        Add(store, "c");
        Assert.Equal(new[] { "c" }, Prompts(store));
        Assert.False(File.Exists(store.PathOf(a)));
    }

    [Fact]
    public void Clear_keeps_favorites()
    {
        var store = new HistoryStore(_dir);
        var a = Add(store, "a");
        var b = Add(store, "b");
        store.SetFavorite(a, true);

        store.Clear();
        Assert.True(File.Exists(store.PathOf(a)));
        Assert.False(File.Exists(store.PathOf(b)));

        var again = new HistoryStore(_dir);
        again.Load();
        Assert.Equal(new[] { "a" }, Prompts(again));
    }

    [Fact]
    public void A_favorite_can_still_be_deleted_by_itself()
    {
        var store = new HistoryStore(_dir);
        var a = Add(store, "a");
        store.SetFavorite(a, true);
        store.Remove(a);
        Assert.Empty(store.Items);
        Assert.False(File.Exists(store.PathOf(a)));
    }

    // The index as version 0.4.1 writes it, without the favorite field.
    [Fact]
    public void A_history_saved_before_favorites_still_opens()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllBytes(Path.Combine(_dir, "old.png"), new byte[] { 1 });
        File.WriteAllText(Path.Combine(_dir, "index.json"), """
            [
              {
                "Id": "0a1b2c",
                "CreatedAt": "2026-12-01T10:00:00+03:00",
                "Prompt": "a red fox",
                "NegativePrompt": "blurry",
                "StyleKey": "none",
                "Resolution": "512x768",
                "GuidanceScale": 7,
                "Seed": 42,
                "RemoveBackground": true,
                "RemoteUrl": null,
                "FileName": "old.png"
              }
            ]
            """);

        var store = new HistoryStore(_dir);
        store.Load();
        var item = Assert.Single(store.Items);
        Assert.Equal("a red fox", item.Prompt);
        Assert.Equal(42, item.Seed);
        Assert.False(item.IsFavorite);

        store.SetFavorite(item, true);
        Assert.True(Assert.Single(HistoryStore.ReadOnlySnapshot(_dir)).IsFavorite);
    }

    [Fact]
    public void A_list_merged_after_a_failed_load_keeps_favorites_past_the_limit()
    {
        var first = new HistoryStore(_dir);
        first.SetFavorite(Add(first, "starred"), true);
        Add(first, "b");
        Add(first, "c");

        var store = new HistoryStore(_dir, maxItems: 2);
        using (new FileStream(Path.Combine(_dir, "index.json"), FileMode.Open, FileAccess.Read, FileShare.None))
            store.Load();
        Assert.True(store.LoadFailed);
        Add(store, "d");
        Assert.Equal(new[] { "d", "c", "starred" }, Prompts(store));
    }
}
