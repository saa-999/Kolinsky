using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public sealed class HistoryStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kolinsky-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private static GenerationResult Ok(long seed = 5) => new("id", true, "https://user.uploads.dev/a.png", null, seed, null);

    [Fact]
    public void Added_items_survive_a_reload_newest_first()
    {
        var store = new HistoryStore(_dir);
        store.Add(new GenerationOptions { Prompt = "first" }, Ok(), new byte[] { 1 }, ".png");
        Thread.Sleep(5);
        store.Add(new GenerationOptions { Prompt = "second" }, Ok(), new byte[] { 2 }, "png");

        var again = new HistoryStore(_dir);
        again.Load();
        Assert.Equal(new[] { "second", "first" }, again.Items.Select(i => i.Prompt));
        Assert.All(again.Items, i => Assert.True(File.Exists(again.PathOf(i))));
    }

    [Fact]
    public void Seed_from_the_page_is_kept()
    {
        var store = new HistoryStore(_dir);
        var item = store.Add(new GenerationOptions { Prompt = "x" }, Ok(1234), new byte[] { 1 }, ".png");
        Assert.Equal(1234, item.Seed);
        Assert.Equal(1234, item.ToOptions().Seed);
    }

    [Fact]
    public void Old_items_are_dropped_past_the_limit()
    {
        var store = new HistoryStore(_dir, maxItems: 2);
        var first = store.Add(new GenerationOptions { Prompt = "1" }, Ok(), new byte[] { 1 }, ".png");
        store.Add(new GenerationOptions { Prompt = "2" }, Ok(), new byte[] { 1 }, ".png");
        store.Add(new GenerationOptions { Prompt = "3" }, Ok(), new byte[] { 1 }, ".png");
        Assert.Equal(2, store.Items.Count);
        Assert.False(File.Exists(store.PathOf(first)));
    }

    [Fact]
    public void Remove_deletes_the_file()
    {
        var store = new HistoryStore(_dir);
        var item = store.Add(new GenerationOptions { Prompt = "x" }, Ok(), new byte[] { 1 }, ".png");
        store.Remove(item);
        Assert.Empty(store.Items);
        Assert.False(File.Exists(store.PathOf(item)));
    }

    [Fact]
    public void Missing_files_are_skipped_on_load()
    {
        var store = new HistoryStore(_dir);
        var item = store.Add(new GenerationOptions { Prompt = "x" }, Ok(), new byte[] { 1 }, ".png");
        File.Delete(store.PathOf(item));
        var again = new HistoryStore(_dir);
        again.Load();
        Assert.Empty(again.Items);
    }

    [Fact]
    public void Broken_index_does_not_crash()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "index.json"), "{ broken");
        var store = new HistoryStore(_dir);
        store.Load();
        Assert.Empty(store.Items);
    }

    [Fact]
    public void Settings_round_trip_and_bad_values_are_fixed()
    {
        var path = Path.Combine(_dir, "settings.json");
        var s = new AppSettings { Language = "xx", CooldownSeconds = 0, Mode = BridgeMode.Direct };
        s.LastOptions.Resolution = "9x9";
        s.Save(path);
        var loaded = AppSettings.Load(path);
        Assert.Equal("ar", loaded.Language);
        Assert.Equal(3, loaded.CooldownSeconds);
        Assert.Equal(BridgeMode.Direct, loaded.Mode);
        Assert.Equal("512x768", loaded.LastOptions.Resolution);
    }

    [Fact]
    public void Old_settings_move_to_direct_mode_once()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "old.json");
        File.WriteAllText(path, "{\"Language\":\"en\",\"Mode\":0}");
        var loaded = AppSettings.Load(path);
        Assert.Equal(BridgeMode.Direct, loaded.Mode);
        Assert.Equal("en", loaded.Language);

        // Once saved with the new version, a later choice of the frame mode is kept.
        loaded.Mode = BridgeMode.Embedded;
        loaded.Save(path);
        Assert.Equal(BridgeMode.Embedded, AppSettings.Load(path).Mode);
    }

    [Fact]
    public void New_settings_default_to_direct_mode()
    {
        Assert.Equal(BridgeMode.Direct, new AppSettings().Mode);
    }
}
