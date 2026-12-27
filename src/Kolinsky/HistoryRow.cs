using System.ComponentModel;
using System.Windows.Media.Imaging;
using Kolinsky.Core;

namespace Kolinsky;

/// <summary>One line in the history list.</summary>
public sealed class HistoryRow : INotifyPropertyChanged
{
    public HistoryRow(HistoryItem item, string fullPath)
    {
        Item = item;
        FullPath = fullPath;
    }

    public HistoryItem Item { get; }
    public string FullPath { get; }
    public string Prompt => Item.Prompt;
    public string Details => $"{Item.Resolution} · {Item.CreatedAt.LocalDateTime:yyyy-MM-dd HH:mm}";

    public bool IsFavorite => Item.IsFavorite;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Call after the item's star changed, so the list redraws it.</summary>
    public void RefreshFavorite() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsFavorite)));

    private BitmapImage? _thumb;

    /// <summary>Small copy of the image, loaded once and not locking the file.</summary>
    public BitmapImage? Thumbnail => _thumb ??= ImageFiles.Load(FullPath, decodeWidth: 96);
}

public static class ImageFiles
{
    public static BitmapImage? Load(string path, int decodeWidth = 0)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bmp.UriSource = new Uri(path);
            if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
