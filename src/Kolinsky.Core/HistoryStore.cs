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
                // Drop entries whose image file is gone.
                _items.AddRange(list.Where(i => !string.IsNullOrEmpty(i.FileName) && File.Exists(PathOf(i)))
                                    .OrderByDescending(i => i.CreatedAt));
            }
            catch (JsonException)
            {
                // A broken index should not stop the app. Keep a copy and start fresh.
                File.Copy(index, index + ".broken", overwrite: true);
            }
        }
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
            return list.Where(i => !string.IsNullOrEmpty(i.FileName) && File.Exists(Path.Combine(folder, Path.GetFileName(i.FileName))))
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
            while (_items.Count > MaxItems)
            {
                var old = _items[^1];
                _items.RemoveAt(_items.Count - 1);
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

    public void Clear()
    {
        lock (_gate)
        {
            foreach (var i in _items) TryDelete(PathOf(i));
            _items.Clear();
            SaveIndex();
        }
    }

    private void SaveIndex()
    {
        var index = Path.Combine(Folder, IndexName);
        var tmp = index + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_items, JsonOptions));
        File.Move(tmp, index, overwrite: true);
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
