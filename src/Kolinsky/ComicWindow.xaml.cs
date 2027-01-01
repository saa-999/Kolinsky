using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Kolinsky.Core;
using Kolinsky.Localization;
using Kolinsky.Services;

namespace Kolinsky;

/// <summary>Makes the pictures in order and calls back with each one's place in the list and its file.</summary>
public delegate Task<bool> MakePictures(IReadOnlyList<GenerationOptions> scenes, Action<int, string> onPicture);

/// <summary>
/// Turns a short story into a comic: split it into scenes, let the user change them, make a picture for
/// each one and lay them out on one page. Closing the window only hides it, so the work isn't lost.
/// </summary>
public partial class ComicWindow : Window
{
    private readonly MakePictures _makePictures;
    private readonly Action _cancel;
    private readonly ObservableCollection<ComicSceneRow> _scenes = new();
    private readonly DispatcherTimer _redraw = new() { Interval = TimeSpan.FromMilliseconds(350) };

    private bool _making;
    private bool _closing;
    private bool _saved;

    // One seed for the whole comic: with the same words for the characters and the style, it keeps the look closer.
    private long _seed = NewSeed();

    private static Loc L => Loc.Instance;

    public ComicWindow(MakePictures makePictures, Action cancel)
    {
        InitializeComponent();
        _makePictures = makePictures;
        _cancel = cancel;
        StoryBox.MaxLength = StorySplitter.MaxStoryLength;
        SceneList.ItemsSource = _scenes;
        _redraw.Tick += (_, _) => DrawPage();
        L.PropertyChanged += OnLanguageChanged;
        FillChoices();
        Refresh();
    }

    public bool HasUnsavedComic => !_saved && _scenes.Any(s => s.HasPicture);

    /// <summary>The main window's status line while it makes this comic's pictures.</summary>
    public void ShowProgress(string text)
    {
        if (_making) StatusText.Text = text;
    }

    public void CloseForGood()
    {
        _closing = true;
        L.PropertyChanged -= OnLanguageChanged;
        Close();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_closing) return;
        e.Cancel = true;
        Hide();
    }

    private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Loc.Language)) return;
        FillChoices();
        Refresh();
    }

    private void FillChoices()
    {
        var style = StyleBox.SelectedValue as string ?? StylePresets.Comic.Key;
        StyleBox.ItemsSource = StylePresets.All.Prepend(StylePresets.Comic)
            .Select(p => KeyValuePair.Create(p.Key, L.IsArabic ? p.NameAr : p.NameEn)).ToList();
        StyleBox.SelectedValue = style;

        var count = Math.Max(0, CountBox.SelectedIndex);
        CountBox.ItemsSource = Enumerable.Range(2, StorySplitter.MaxScenes - 1).Select(n => n.ToString())
            .Prepend(L["Comic_CountAuto"]).ToList();
        CountBox.SelectedIndex = count;
    }

    // ---------- scenes ----------

    private void OnSplit(object sender, RoutedEventArgs e)
    {
        int? count = CountBox.SelectedIndex > 0 ? CountBox.SelectedIndex + 1 : null;
        var scenes = StorySplitter.Split(StoryBox.Text, count);
        if (scenes.Count == 0)
        {
            StatusText.Text = L["Comic_NoStory"];
            StoryBox.Focus();
            return;
        }
        if (_scenes.Any(s => s.HasPicture) &&
            MessageBox.Show(this, L["Comic_SplitAgain"], "Kolinsky", MessageBoxButton.YesNo, MessageBoxImage.Question,
                MessageBoxResult.No) != MessageBoxResult.Yes) return;

        _scenes.Clear();
        _seed = NewSeed();
        foreach (var scene in scenes) Add(scene);
        ScenesScroll.ScrollToTop();
        Refresh();
        StatusText.Text = L.Format(scenes.Count < count ? "Comic_SplitFewer" : "Comic_SplitDone", scenes.Count);
    }

    private void OnAddScene(object sender, RoutedEventArgs e)
    {
        Add("");
        Refresh();
        ScenesScroll.ScrollToBottom();
    }

    private void OnRemoveScene(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        _scenes.Remove(row);
        Refresh();
    }

    private void Add(string text)
    {
        var row = new ComicSceneRow(text, text);
        row.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ComicSceneRow.Caption) or nameof(ComicSceneRow.Picture)) PageChanged();
        };
        _scenes.Add(row);
    }

    private static ComicSceneRow? RowOf(object sender) => (sender as FrameworkElement)?.DataContext as ComicSceneRow;

    // ---------- pictures ----------

    private async void OnMake(object sender, RoutedEventArgs e) =>
        await MakeAsync(_scenes.Where(s => !s.HasPicture).ToList(), _seed);

    // The shared seed would give much the same picture again.
    private async void OnNewPicture(object sender, RoutedEventArgs e)
    {
        if (RowOf(sender) is { } row) await MakeAsync(new List<ComicSceneRow> { row }, null);
    }

    private async Task MakeAsync(IReadOnlyList<ComicSceneRow> rows, long? seed)
    {
        if (_making || rows.Count == 0) return;
        var style = StyleBox.SelectedValue as string ?? StylePresets.Comic.Key;
        var requests = new List<GenerationOptions>();
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Description))
            {
                StatusText.Text = L.Format("Comic_SceneEmpty", row.Number);
                return;
            }
            var request = ComicRequest.For(row.Description, CharactersBox.Text, style,
                ComicLayout.ResolutionFor(row.Number - 1, _scenes.Count), seed);
            if (request.Validate().Count > 0)
            {
                StatusText.Text = L.Format("Comic_SceneTooLong", row.Number);
                return;
            }
            requests.Add(request);
        }

        _making = true;
        Refresh();
        var done = false;
        try
        {
            done = await _makePictures(requests, (index, file) => rows[index].Picture = ImageFiles.Load(file));
        }
        finally
        {
            _making = false;
            Refresh();
        }
        if (done) StatusText.Text = L[_scenes.All(s => s.HasPicture) ? "Comic_Done" : "Status_Done"];
        else if (rows.Any(r => r.HasPicture) && rows.Count > 1) StatusText.Text = L.Format("Comic_Rest", StatusText.Text);
    }

    private void OnCancel(object sender, RoutedEventArgs e) => _cancel();

    // ---------- page ----------

    /// <summary>Matches numbers, buttons and the page to the scenes.</summary>
    private void Refresh()
    {
        for (var i = 0; i < _scenes.Count; i++) _scenes[i].Number = i + 1;
        var missing = _scenes.Count(s => !s.HasPicture);

        ScenesEmpty.Visibility = _scenes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        StoryPanel.IsEnabled = SceneList.IsEnabled = !_making;
        AddButton.IsEnabled = !_making && _scenes.Count < StorySplitter.MaxScenes;
        MakeButton.IsEnabled = !_making && missing > 0;
        MakeButton.Content = missing > 0 ? L.Format("Comic_Make", missing) : L["Comic_MakeNone"];
        CancelButton.IsEnabled = _making;
        Busy.Visibility = _making ? Visibility.Visible : Visibility.Collapsed;
        PageChanged();
    }

    /// <summary>Draws the page again once the typing stops.</summary>
    private void PageChanged()
    {
        _saved = false;
        SaveButton.IsEnabled = CopyButton.IsEnabled = !_making && _scenes.Count > 0 && _scenes.All(s => s.HasPicture);
        _redraw.Stop();
        _redraw.Start();
    }

    private void DrawPage()
    {
        _redraw.Stop();
        Page.Source = _scenes.Count == 0 ? null
            : ComicRenderer.Render(TitleBox.Text, _scenes.Select(s => new ComicScene(s.Caption, s.Picture)).ToList());
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = MainWindow.SafeFileName(TitleBox.Text.Trim().Length > 0 ? TitleBox.Text : L["Comic_Open"]),
            Filter = "PNG (*.png)|*.png|JPEG (*.jpg)|*.jpg",
            AddExtension = true,
            DefaultExt = ".png",
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            DrawPage(); // with the last words typed
            BitmapEncoder encoder = Path.GetExtension(dialog.FileName).ToLowerInvariant() is ".jpg" or ".jpeg"
                ? new JpegBitmapEncoder { QualityLevel = 92 }
                : new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create((BitmapSource)Page.Source));
            using (var file = File.Create(dialog.FileName)) encoder.Save(file);
            _saved = true;
            StatusText.Text = L["Comic_Saved"];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = L.Format("Status_SaveFailed", ex.Message);
        }
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        DrawPage();
        try
        {
            Clipboard.SetImage((BitmapSource)Page.Source);
            StatusText.Text = L["Comic_Copied"];
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            StatusText.Text = L["Status_ClipboardBusy"];
        }
    }

    // ---------- small things ----------

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _making)
        {
            e.Handled = true;
            _cancel();
        }
        else if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control && SaveButton.IsEnabled)
        {
            e.Handled = true;
            OnSave(sender, e);
        }
    }

    private void OnTitleChanged(object sender, TextChangedEventArgs e)
    {
        OnTextDirectionChanged(sender, e);
        PageChanged();
    }

    /// <summary>A box follows the language typed in it, not the window's.</summary>
    private void OnTextDirectionChanged(object sender, TextChangedEventArgs e)
    {
        var box = (TextBox)sender;
        if (box.Text.Any(char.IsLetter)) box.FlowDirection = ComicSceneRow.DirectionOf(box.Text);
        else box.ClearValue(FlowDirectionProperty);
    }

    private static long NewSeed() => Random.Shared.Next(1, int.MaxValue);
}
