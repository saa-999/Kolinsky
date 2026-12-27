using System.Text.Json;

namespace Kolinsky.Core;

/// <summary>
/// Keeps made images on disk: one folder with the image files and an index.json.
/// </summary>
public sealed class HistoryStore
{
    public const int DefaultMaxItems = 200;
    private const string IndexName = "index.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly List<HistoryItem> _items = new();
    private readonly object _gate = new();

    public HistoryStore(string folder, int maxItems = DefaultMaxItems)
    {
        Folder = folder;
        MaxItems = maxItems;
        Directory.CreateDirectory(folder);
    }

    public string Folder { get; }

    /// <summary>How many images to keep, not counting favorites.</summary>
    public int MaxItems { get; }

    /// <summary>Newest first.</summary>
    public IReadOnlyList<HistoryItem> Items
    {
        get { lock (_gate) return _items.ToList(); }
    }

    public string PathOf(HistoryItem item) => Path.Combine(Folder, Path.GetFileName(item.FileName));

    public void Load()
    {
        lock (_gate)
        {
            _items.Clear();
            var index = Path.Combine(Folder, IndexName);
            if (!File.Exists(index)) return;
            try
            {
                var list = JsonSerializer.Deserialize<List<HistoryItem>>(File.ReadAllText(index), JsonOptions);
                if (list == null) return;
                // Drop entries whose image file is gone, and entries a hand edit left half empty.
                _items.AddRange(list.Where(i => i != null && !string.IsNullOrEmpty(i.FileName) && File.Exists(PathOf(i)))
                                    .Select(Repair)
                                    .OrderByDescending(i => i.CreatedAt));
            }
            catch (JsonException)
            {
                // A broken index should not stop the app. Keep a copy and start fresh.
                try { File.Copy(index, index + ".broken", overwrite: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The index is locked or can't be read. Start with an empty list and leave the file alone.
                LoadFailed = true;
            }
        }
    }

    /// <summary>
    /// True when <see cref="Load"/> couldn't read the index. The next save reads it again and keeps
    /// its entries, so the saved list isn't replaced by an empty one.
    /// </summary>
    public bool LoadFailed { get; private set; }

    private static HistoryItem Repair(HistoryItem i)
    {
        i.Id = string.IsNullOrWhiteSpace(i.Id) ? Guid.NewGuid().ToString("N") : i.Id;
        i.Prompt ??= "";
        i.NegativePrompt ??= "";
        i.StyleKey ??= StylePresets.NoneKey;
        i.Resolution ??= "";
        return i;
    }

    /// <summary>
    /// Reads the saved list without changing anything on disk, for other processes such as the
    /// MCP server. Returns an empty list when the index is missing, locked or half written.
    /// </summary>
    public static IReadOnlyList<HistoryItem> ReadOnlySnapshot(string folder)
    {
        var index = Path.Combine(folder, IndexName);
        try
        {
            using var stream = new FileStream(index, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var list = JsonSerializer.Deserialize<List<HistoryItem>>(stream, JsonOptions) ?? new();
            return list.Where(i => i != null && !string.IsNullOrEmpty(i.FileName) && File.Exists(Path.Combine(folder, Path.GetFileName(i.FileName))))
                       .OrderByDescending(i => i.CreatedAt)
                       .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return Array.Empty<HistoryItem>();
        }
    }

    /// <summary>Writes the image file and adds it to the top of the list.</summary>
    public HistoryItem Add(GenerationOptions options, GenerationResult result, byte[] imageBytes, string extension)
    {
        if (imageBytes.Length == 0) throw new ArgumentException("Image is empty.", nameof(imageBytes));
        if (!extension.StartsWith('.')) extension = "." + extension;

        var fileName = $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}{extension}";
        var item = HistoryItem.From(options, result, fileName);
        File.WriteAllBytes(PathOf(item), imageBytes);

        lock (_gate)
        {
            _items.Insert(0, item);
            foreach (var old in OverLimit(_items).ToList())
            {
                _items.Remove(old);
                TryDelete(PathOf(old));
            }
            SaveIndex();
        }
        return item;
    }

    public void Remove(HistoryItem item)
    {
        lock (_gate)
        {
            if (_items.RemoveAll(i => i.Id == item.Id) == 0) return;
            TryDelete(PathOf(item));
            SaveIndex();
        }
    }

    /// <summary>
    /// Stars or unstars an image. An unstarred image counts toward the limit again, but nothing is
    /// deleted here: the next <see cref="Add"/> trims the list.
    /// </summary>
    public void SetFavorite(HistoryItem item, bool favorite)
    {
        lock (_gate)
        {
            var saved = _items.Find(i => i.Id == item.Id);
            if (saved == null || saved.IsFavorite == favorite) return;
            saved.IsFavorite = favorite;
            try
            {
                SaveIndex();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Don't show a star that would be gone after a restart.
                saved.IsFavorite = !favorite;
                throw;
            }
        }
    }

    /// <summary>Deletes every image except the favorites.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            foreach (var i in _items.Where(i => !i.IsFavorite)) TryDelete(PathOf(i));
            _items.RemoveAll(i => !i.IsFavorite);
            SaveIndex();
        }
    }

    /// <summary>The oldest images past the limit. Favorites are never among them.</summary>
    private IEnumerable<HistoryItem> OverLimit(IEnumerable<HistoryItem> newestFirst) =>
        newestFirst.Where(i => !i.IsFavorite).Skip(MaxItems);

    private void SaveIndex()
    {
        if (LoadFailed && !TryMergeSavedIndex()) return;
        var index = Path.Combine(Folder, IndexName);
        var tmp = index + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_items, JsonOptions));
        File.Move(tmp, index, overwrite: true);
    }

    /// <summary>
    /// After a failed load, reads the saved list again and adds its entries to the ones made since,
    /// so writing the index doesn't drop them. False when the index still can't be read.
    /// </summary>
    private bool TryMergeSavedIndex()
    {
        var index = Path.Combine(Folder, IndexName);
        try
        {
            var saved = File.Exists(index)
                ? JsonSerializer.Deserialize<List<HistoryItem>>(File.ReadAllText(index), JsonOptions) ?? new()
                : new List<HistoryItem>();
            var known = _items.Select(i => i.Id).ToHashSet();
            var merged = _items.Concat(saved.Where(i => i != null && !string.IsNullOrEmpty(i.FileName)
                                                       && !known.Contains(i.Id) && File.Exists(PathOf(i)))
                                            .Select(Repair))
                               .OrderByDescending(i => i.CreatedAt)
                               .ToList();
            foreach (var old in OverLimit(merged).ToList()) merged.Remove(old);
            _items.Clear();
            _items.AddRange(merged);
        }
        catch (JsonException)
        {
            try { File.Copy(index, index + ".broken", overwrite: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        LoadFailed = false;
        return true;
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
