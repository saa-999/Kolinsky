using System.Windows;
using Kolinsky.Core;

namespace Kolinsky;

// The comic window makes its pictures through this window, so they share its browser, its wait
// between images, its hourly limit and its history.
public partial class MainWindow
{
    private ComicWindow? _comic;
    private bool _comicRunning;

    private void OnOpenComic(object sender, RoutedEventArgs e)
    {
        _comic ??= new ComicWindow(MakeComicPicturesAsync, () => OnCancel(this, new RoutedEventArgs()));
        _comic.Show();
        if (_comic.WindowState == WindowState.Minimized) _comic.WindowState = WindowState.Normal;
        _comic.Activate();
    }

    /// <summary>Makes the pictures in order. False when one of them wasn't made; the status line says why.</summary>
    private async Task<bool> MakeComicPicturesAsync(IReadOnlyList<GenerationOptions> scenes, Action<int, string> onPicture)
    {
        if (_bridge == null || !_browserReady.Task.IsCompleted)
        {
            SetStatus(L[_browserReady.Task.IsCompleted ? "Status_InitFailed" : "Status_Starting"]);
            return false;
        }
        if (_bridge.IsBusy || _cts != null || _batchCts != null || _updating)
        {
            // Not SetStatus: the status line belongs to the image being made.
            _comic?.ShowProgress(L["Comic_Busy"]);
            return false;
        }
        var wait = _throttle.TimeUntilAllowed();
        if (wait > TimeSpan.FromMinutes(1))
        {
            SetStatus(WaitText(wait));
            return false;
        }

        _comicRunning = true;
        try
        {
            return await RunBatchAsync(scenes, (index, item) => onPicture(index, _history.PathOf(item)));
        }
        finally
        {
            _comicRunning = false;
        }
    }

    /// <summary>Closes the comic window with this one. False when the user wants to go back and save the comic.</summary>
    private bool CloseComic()
    {
        if (_comic == null) return true;
        if (_comic.HasUnsavedComic && !_updating &&
            MessageBox.Show(this, L["Comic_CloseUnsaved"], "Kolinsky", MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) != MessageBoxResult.Yes) return false;
        _comic.CloseForGood();
        _comic = null;
        return true;
    }
}
