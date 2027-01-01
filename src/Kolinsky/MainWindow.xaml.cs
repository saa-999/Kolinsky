using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Kolinsky.Core;
using Kolinsky.Localization;
using Kolinsky.Services;

namespace Kolinsky;

public partial class MainWindow : Window
{
    private const double BrowserOpenHeight = 340;
    private const int AutoShowBrowserAfterSeconds = 30;

    private static readonly string DataFolder = AppPaths.DataFolder;
    private static readonly string SettingsPath = AppPaths.SettingsFile;

    private readonly AppSettings _settings;
    private readonly HistoryStore _history;
    private readonly RequestThrottle _throttle;
    private readonly ObservableCollection<HistoryRow> _rows = new();
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };

    private readonly Updater _updater = new();
    private bool _updating;
    private PerchanceBridge? _bridge;
    private CancellationTokenSource? _cts;
    private DateTime _startedAt;
    private bool _browserOpen;
    private bool _autoOpenedBrowser;
    private ChatView? _chat;
    private bool _chatOpen;
    private bool _loadingUi;
    private HistoryRow? _current;

    // Several images from one click: the batch's own cancel switch, and which image is being made
    private CancellationTokenSource? _batchCts;
    private (int Index, int Count)? _batch;

    // Where a drag of the preview image started
    private Point? _dragStart;

    private bool _makingSticker;

    private readonly ArabicTranslator _translator = new(Path.Combine(AppContext.BaseDirectory, "Web"));

    // MCP: the pipe server, the name of the AI app whose image is being made, and a signal for "browser ready"
    private McpHost? _mcp;
    private string? _mcpClient;
    // True when the browser started, false when it couldn't, so a waiting MCP request doesn't sit out its full wait.
    private readonly TaskCompletionSource<bool> _browserReady = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private Loc L => Loc.Instance;

    private sealed record Choice(string Key, string Name);

    public MainWindow()
    {
        InitializeComponent();
        LoadLogo();
        MoveOldData();

        _settings = AppSettings.Load(SettingsPath);
        _history = new HistoryStore(Path.Combine(DataFolder, "history"));
        _throttle = new RequestThrottle(TimeSpan.FromSeconds(_settings.CooldownSeconds), _settings.MaxPerHour);
        _clock.Tick += OnClockTick;

        L.Language = _settings.Language;
        HistoryList.ItemsSource = _rows;
        CollectionViewSource.GetDefaultView(_rows).Filter = o =>
            o is HistoryRow row && row.Item.Matches(HistorySearchBox.Text);
        AutoUpdateBox.IsChecked = _settings.AutoCheckUpdates;
        RefreshUpdateTexts();

        // Started by Kolinsky.Mcp.exe: stay out of the way until the user is needed.
        if (Environment.GetCommandLineArgs().Contains(AppPaths.FromMcpSwitch))
            WindowState = WindowState.Minimized;
        TranslateBox.IsChecked = _settings.TranslateArabic;
        McpBox.IsChecked = _settings.McpEnabled;
        ApplyMcpState();
    }

    // ---------- start-up ----------

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Dark title bar on Windows 10 (20H1+) and 11, matching the window colors.</summary>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        var on = 1;
        _ = DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
        var caption = 0x00171514;                                 // COLORREF (BGR) for #141517
        _ = DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int)); // DWMWA_CAPTION_COLOR, Windows 11 only
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _loadingUi = true;
        FillChoices();
        ApplyOptions(_settings.LastOptions);
        _loadingUi = false;

        // A history problem must never keep the browser from starting.
        try
        {
            _history.Load();
            foreach (var item in _history.Items)
                _rows.Add(new HistoryRow(item, _history.PathOf(item)));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { }

        ShowLastUpdateError();
        _ = AutoCheckForUpdatesAsync();
        await StartBrowserAsync();
        if (_history.LoadFailed && _bridge != null) SetStatus(L["Status_HistoryUnreadable"]);
    }

    /// <summary>The update script leaves a note when it couldn't copy the new files.</summary>
    private void ShowLastUpdateError()
    {
        if (!File.Exists(AppPaths.UpdateErrorFile)) return;
        try { File.Delete(AppPaths.UpdateErrorFile); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        UpdateText.Text = L["Upd_CopyFailed"];
        UpdateBar.Visibility = Visibility.Visible;
        UpdateNowButton.Visibility = Visibility.Collapsed;
    }

    // ---------- updates ----------

    private async Task AutoCheckForUpdatesAsync()
    {
        if (!UpdateInfo.ShouldAutoCheck(_settings.AutoCheckUpdates, _settings.LastUpdateCheck, DateTimeOffset.Now))
            return;
        var result = await _updater.CheckAsync();
        _settings.LastUpdateCheck = DateTimeOffset.Now;
        SaveSettings();
        if (result == UpdateCheckResult.Available) ShowUpdateBar();
    }

    private void OnOpenSettings(object sender, RoutedEventArgs e)
    {
        RefreshUpdateTexts();
        SettingsPopup.IsOpen = !SettingsPopup.IsOpen;
    }

    private void OnAutoUpdateChanged(object sender, RoutedEventArgs e)
    {
        _settings.AutoCheckUpdates = AutoUpdateBox.IsChecked == true;
        SaveSettings();
    }

    private async void OnCheckNow(object sender, RoutedEventArgs e)
    {
        CheckNowButton.IsEnabled = false;
        UpdateCheckText.Text = L["Upd_Checking"];
        var result = await _updater.CheckAsync();
        _settings.LastUpdateCheck = DateTimeOffset.Now;
        SaveSettings();
        CheckNowButton.IsEnabled = true;
        UpdateCheckText.Text = result switch
        {
            UpdateCheckResult.Available => L.Format("Upd_Available", _updater.Latest!.VersionText),
            UpdateCheckResult.UpToDate => L["Upd_Latest"],
            _ => L["Upd_Failed"],
        };
        if (result == UpdateCheckResult.Available) ShowUpdateBar();
    }

    private void ShowUpdateBar()
    {
        if (_updater.Latest == null) return;
        UpdateText.Text = L.Format("Upd_Available", _updater.Latest.VersionText);
        UpdateNowButton.Visibility = Visibility.Visible;
        UpdateBar.Visibility = Visibility.Visible;
    }

    private void RefreshUpdateTexts()
    {
        VersionText.Text = L.Format("CurrentVersion", Updater.CurrentVersion.ToString(3));
        UpdateCheckText.Text = "";
        if (UpdateBar.Visibility == Visibility.Visible && !_updating) ShowUpdateBar();
    }

    private void OnWhatsNew(object sender, RoutedEventArgs e)
    {
        if (_updater.Latest != null) Updater.OpenPage(_updater.Latest.PageUrl);
    }

    private void OnUpdateLater(object sender, RoutedEventArgs e) => UpdateBar.Visibility = Visibility.Collapsed;

    private async void OnUpdateNow(object sender, RoutedEventArgs e)
    {
        var latest = _updater.Latest;
        if (latest == null || _updating) return;
        if (_cts != null || _batchCts != null)
        {
            UpdateText.Text = L["Upd_WaitImage"];
            return;
        }
        if (latest.Sha256 == null || !Updater.CanWriteAppFolder())
        {
            UpdateText.Text = L["Upd_Manual"];
            Updater.OpenPage(latest.PageUrl);
            return;
        }

        _updating = true;
        UpdateNowButton.IsEnabled = LaterButton.IsEnabled = GenerateButton.IsEnabled = false;
        try
        {
            var progress = new Progress<int>(p => UpdateText.Text = L.Format("Upd_Downloading", p));
            UpdateText.Text = L.Format("Upd_Downloading", 0);
            await _updater.PrepareInstallAsync(latest, progress, CancellationToken.None);
            UpdateText.Text = L["Upd_Restarting"];
            // A running Kolinsky.Mcp.exe would keep its file locked during the swap.
            if (_mcp != null) await _mcp.ShutdownClientsAsync(TimeSpan.FromSeconds(5));
            await Task.Delay(400);
            Application.Current.Shutdown();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _updating = false;
            UpdateText.Text = L.Format("Upd_Error", ex.Message);
            UpdateNowButton.IsEnabled = LaterButton.IsEnabled = true;
            GenerateButton.IsEnabled = _bridge != null;
        }
    }

    private async Task StartBrowserAsync()
    {
        SetStatus(L["Status_Starting"]);
        GenerateButton.IsEnabled = false;
        try
        {
            _bridge = new PerchanceBridge(Browser, Path.Combine(AppContext.BaseDirectory, "Web"));
            _bridge.Log += (_, note) =>
            {
                if (note == "warmed" && !(_bridge?.IsBusy ?? false)) SetStatus(L["Status_Warmed"]);
            };
            await _bridge.InitializeAsync(Path.Combine(DataFolder, "webview"), _settings.Mode);
            SetStatus(L["Status_Ready"]);
            _browserReady.TrySetResult(true);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _bridge = null;
            _browserReady.TrySetResult(false);
            SetStatus(L["Status_InitFailed"] + " (" + ex.Message + ")");
            return;
        }
        GenerateButton.IsEnabled = true;
    }

    // ---------- choices and options ----------

    private void FillChoices()
    {
        var style = (StyleBox.SelectedItem as StyleTile)?.Key ?? _settings.LastOptions.StyleKey;
        StyleBox.ItemsSource = StylePresets.All
            .Select(p => new StyleTile(p.Key, L.IsArabic ? p.NameAr : p.NameEn)).ToList();
        SelectStyle(style);

        if (ResolutionBox.ItemsSource == null)
            ResolutionBox.ItemsSource = GenerationOptions.Resolutions;

        if (BatchBox.ItemsSource == null)
        {
            BatchBox.ItemsSource = Enumerable.Range(1, GenerationOptions.MaxBatch).ToList();
            BatchBox.SelectedItem = _settings.BatchCount;
        }

        var wasLoading = _loadingUi;
        _loadingUi = true;
        ModeBox.DisplayMemberPath = nameof(Choice.Name);
        ModeBox.ItemsSource = new List<Choice>
        {
            new(nameof(BridgeMode.Embedded), L["ModeEmbedded"]),
            new(nameof(BridgeMode.Direct), L["ModeDirect"]),
        };
        ModeBox.SelectedIndex = _settings.Mode == BridgeMode.Direct ? 1 : 0;
        _loadingUi = wasLoading;
    }

    private void SelectStyle(string? key) =>
        StyleBox.SelectedItem = StyleBox.Items.Cast<StyleTile>().FirstOrDefault(t => t.Key == key) ?? StyleBox.Items[0];

    /// <summary>Ctrl + click takes the selection off a tile. That means "No style", so show it as picked.</summary>
    private void OnStyleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (StyleBox.SelectedItem == null && StyleBox.HasItems) StyleBox.SelectedIndex = 0;
    }

    private void ApplyOptions(GenerationOptions o)
    {
        PromptBox.Text = o.Prompt;
        NegativeBox.Text = o.NegativePrompt;
        SelectStyle(o.StyleKey);
        ResolutionBox.SelectedItem = GenerationOptions.Resolutions.Contains(o.Resolution) ? o.Resolution : "512x768";
        GuidanceSlider.Value = o.GuidanceScale;
        GuidanceValue.Text = o.GuidanceScale.ToString("0.#", CultureInfo.InvariantCulture);
        RandomSeedBox.IsChecked = o.Seed == null;
        SeedBox.Text = o.Seed?.ToString(CultureInfo.InvariantCulture) ?? "";
        RemoveBgBox.IsChecked = o.RemoveBackground;
    }

    /// <summary>Reads the form. Returns null and shows a message when something is wrong.</summary>
    private GenerationOptions? ReadOptions()
    {
        long? seed = null;
        if (RandomSeedBox.IsChecked != true)
        {
            if (!long.TryParse(SeedBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var s) || s < 0)
            {
                SetStatus(L["Err_bad_seed"]);
                return null;
            }
            seed = s;
        }

        var o = new GenerationOptions
        {
            Prompt = PromptBox.Text.Trim(),
            NegativePrompt = NegativeBox.Text.Trim(),
            StyleKey = (StyleBox.SelectedItem as StyleTile)?.Key ?? StylePresets.NoneKey,
            Resolution = ResolutionBox.SelectedItem as string ?? "512x768",
            GuidanceScale = GuidanceSlider.Value,
            Seed = seed,
            RemoveBackground = RemoveBgBox.IsChecked == true,
        };

        var errors = o.Validate();
        if (errors.Count > 0)
        {
            SetStatus(L["Err_" + errors[0]]);
            return null;
        }
        return o;
    }

    // ---------- making an image ----------

    private async void OnGenerate(object sender, RoutedEventArgs e) => await GenerateAsync();

    private async void OnPromptKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            e.Handled = true;
            if (GenerateButton.IsEnabled) await GenerateAsync();
        }
    }

    private async Task GenerateAsync()
    {
        if (_bridge == null || _bridge.IsBusy || _cts != null || _batchCts != null || _updating) return;
        var options = ReadOptions();
        if (options == null) return;

        var wait = _throttle.TimeUntilAllowed();
        if (wait > TimeSpan.Zero)
        {
            SetStatus(WaitText(wait));
            return;
        }

        var count = BatchBox.SelectedItem as int? ?? 1;
        _settings.LastOptions = options.Clone();
        _settings.BatchCount = count;
        SaveSettings();

        if (count <= 1)
        {
            await RunGenerationAsync(options, CancellationToken.None);
            return;
        }
        await RunBatchAsync(Enumerable.Range(0, count).Select(options.ForBatchIndex).ToList());
    }

    private string WaitText(TimeSpan wait) => wait > TimeSpan.FromMinutes(1)
        ? L.Format("Status_HourCap", Math.Ceiling(wait.TotalMinutes))
        : L.Format("Status_Wait", Math.Ceiling(wait.TotalSeconds));

    /// <summary>
    /// Makes several images one after another, waiting out the pause between images. Stops at the first
    /// image that doesn't finish, when the user cancels, or when the hourly limit is reached.
    /// </summary>
    /// <param name="onImage">Called after each image with its place in the list.</param>
    /// <returns>True when every image was made.</returns>
    private async Task<bool> RunBatchAsync(IReadOnlyList<GenerationOptions> images, Action<int, HistoryItem>? onImage = null)
    {
        _batchCts = new CancellationTokenSource();
        var ct = _batchCts.Token;
        var made = 0;
        SetBusy(false); // locks the controls for the whole batch, a first wait included
        try
        {
            for (var i = 0; i < images.Count; i++)
            {
                if (!await WaitForNextImageAsync(i + 1, images.Count, made, ct)) return false;

                _batch = (i + 1, images.Count);
                var (outcome, item, _) = await RunGenerationAsync(images[i], ct);
                if (outcome != Outcome.Done || item == null) return false;
                made++;
                onImage?.Invoke(i, item);
            }
            SetStatus(L.Format("Batch_Done", made));
            return true;
        }
        finally
        {
            _batch = null;
            _batchCts.Dispose();
            _batchCts = null;
            SetBusy(false);
        }
    }

    /// <summary>Waits until the next image may start. False when cancelled or when the hourly limit is reached.</summary>
    private async Task<bool> WaitForNextImageAsync(int number, int count, int made, CancellationToken ct)
    {
        while (true)
        {
            var wait = _throttle.TimeUntilAllowed();
            if (wait <= TimeSpan.Zero) return !ct.IsCancellationRequested;
            if (wait > TimeSpan.FromMinutes(1))
            {
                SetStatus(L.Format("Batch_HourCap", made));
                return false;
            }
            SetStatus(L.Format("Batch_Next", number, count, Math.Ceiling(wait.TotalSeconds)));
            try { await Task.Delay(wait < TimeSpan.FromSeconds(1) ? wait : TimeSpan.FromSeconds(1), ct); }
            catch (OperationCanceledException)
            {
                SetStatus(L["Status_Cancelled"]);
                return false;
            }
        }
    }

    private enum Outcome { Done, Failed, TimedOut, Cancelled, Error }

    /// <summary>
    /// Makes one image and adds it to the history. Shared by the Generate button and MCP requests;
    /// the caller has already checked the options, the throttle and that the bridge is free.
    /// </summary>
    private async Task<(Outcome Outcome, HistoryItem? Item, string? Detail)> RunGenerationAsync(
        GenerationOptions options, CancellationToken external)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(external);
        SetBusy(true);

        try
        {
            if (!await TranslateOptionsAsync(options, _cts.Token))
                return (Outcome.Error, null, "the Arabic description couldn't be translated to English");

            _throttle.Record(); // after the translation, so a description that can't be sent doesn't use up a turn
            var result = await _bridge!.GenerateAsync(options, TimeSpan.FromSeconds(_settings.TimeoutSeconds), _cts.Token);
            if (!result.Ok)
            {
                SetStatus(L.Format("Status_Failed", result.Error ?? "?"));
                return (Outcome.Failed, null, result.Error);
            }

            _clock.Stop();
            SetStatus(L["Status_Downloading"]);
            var (bytes, ext) = await _bridge.FetchImageAsync(result, _cts.Token);
            var item = _history.Add(options, result, bytes, ext);

            var row = new HistoryRow(item, _history.PathOf(item));
            if (HistorySearchBox.Text.Length > 0) HistorySearchBox.Text = ""; // a search could hide the new image
            _rows.Insert(0, row);
            RemoveTrimmedRows();
            HistoryList.SelectedItem = row; // shows it in the preview

            if (_autoOpenedBrowser) SetBrowserOpen(false);
            SetStatus(_mcpClient != null ? L.Format("Mcp_Done", _mcpClient) : BatchText(L["Status_Done"]));
            return (Outcome.Done, item, null);
        }
        catch (TimeoutException)
        {
            SetBrowserOpen(true);
            SetStatus(L["Status_TimedOut"]);
            return (Outcome.TimedOut, null, null);
        }
        catch (OperationCanceledException)
        {
            SetStatus(L["Status_Cancelled"]);
            return (Outcome.Cancelled, null, null);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus(L.Format("Status_Error", ex.Message));
            return (Outcome.Error, null, ex.Message);
        }
        finally
        {
            SetBusy(false);
            _cts?.Dispose();
            _cts = null;
        }
    }

    // ---------- Arabic descriptions ----------

    /// <summary>
    /// Fills in the English texts of <paramref name="options"/> when they are in Arabic.
    /// False when that failed, with the reason in the status line.
    /// </summary>
    private async Task<bool> TranslateOptionsAsync(GenerationOptions options, CancellationToken ct)
    {
        TranslationPanel.Visibility = Visibility.Collapsed;
        if (!_settings.TranslateArabic ||
            !(ArabicText.IsArabic(options.Prompt) || ArabicText.IsArabic(options.NegativePrompt))) return true;

        _clock.Stop(); // it would write "Making the image" over this status
        SetStatus(BatchText(L["Status_Translating"]));
        try
        {
            var english = await ToEnglishAsync(new[] { options.Prompt, options.NegativePrompt }, ct);
            if (english[0].Length > GenerationOptions.MaxPromptLength)
            {
                SetStatus(L["Status_TranslationTooLong"]);
                return false;
            }
            if (english[0] != options.Prompt) options.EnglishPrompt = english[0];
            if (english[1] != options.NegativePrompt) options.EnglishNegativePrompt = english[1];
        }
        catch (TranslationException)
        {
            SetStatus(L["Status_TranslateFailed"]);
            return false;
        }
        if (options.EnglishPrompt != null)
        {
            TranslationText.Text = options.EnglishPrompt;
            TranslationPanel.Visibility = Visibility.Visible;
        }
        _startedAt = DateTime.Now;
        OnClockTick(null, EventArgs.Empty);
        _clock.Start();
        return true;
    }

    /// <summary>English versions of <paramref name="texts"/>, in the same order. Texts that aren't Arabic come back as they are.</summary>
    private Task<IReadOnlyList<string>> ToEnglishAsync(IReadOnlyList<string> texts, CancellationToken ct) =>
        _translator.ToEnglishAsync(Browser.CoreWebView2.Environment,
            new System.Windows.Interop.WindowInteropHelper(this).Handle, texts, ct);

    private void OnEditTranslation(object sender, RoutedEventArgs e)
    {
        PromptBox.Text = TranslationText.Text;
        PromptBox.Focus();
        PromptBox.CaretIndex = PromptBox.Text.Length;
    }

    private void OnTranslateChanged(object sender, RoutedEventArgs e)
    {
        _settings.TranslateArabic = TranslateBox.IsChecked == true;
        SaveSettings();
    }

    /// <summary>Arabic text reads from the right, whatever language the window is in.</summary>
    private void OnDescriptionChanged(object sender, TextChangedEventArgs e)
    {
        var box = (TextBox)sender;
        if (box == PromptBox) TranslationPanel.Visibility = Visibility.Collapsed; // it was for the old text
        var direction = ArabicText.IsArabic(box.Text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        if (box.FlowDirection != direction) box.FlowDirection = direction;
    }

    // ---------- MCP ----------

    private void OnMcpChanged(object sender, RoutedEventArgs e)
    {
        _settings.McpEnabled = McpBox.IsChecked == true;
        SaveSettings();
        ApplyMcpState();
    }

    /// <summary>Starts or stops the pipe server to match the setting.</summary>
    private void ApplyMcpState()
    {
        if (_settings.McpEnabled && _mcp == null)
        {
            _mcp = new McpHost((request, client, ct) =>
                Dispatcher.InvokeAsync(() => GenerateForMcpAsync(request, client, ct)).Task.Unwrap());
            _mcp.Start();
            if (!_mcp.IsServing) { _mcp.Dispose(); _mcp = null; }
        }
        else if (!_settings.McpEnabled && _mcp != null)
        {
            _mcp.Dispose();
            _mcp = null;
        }

        McpSetupPanel.Visibility = _settings.McpEnabled ? Visibility.Visible : Visibility.Collapsed;
        McpStatusText.Text = !_settings.McpEnabled ? ""
            : _mcp == null ? L["Mcp_OtherWindow"]
            : File.Exists(McpExePath) ? L["Mcp_On"]
            : L["Mcp_ExeMissing"];
    }

    private static string McpExePath => Path.Combine(AppContext.BaseDirectory, McpSetup.ExeName);

    private void OnCopyClaudeSetup(object sender, RoutedEventArgs e) =>
        CopySetup(McpSetup.ClaudeDesktop(McpExePath), "Mcp_CopiedClaude");

    private void OnCopyVsCodeSetup(object sender, RoutedEventArgs e) =>
        CopySetup(McpSetup.VsCode(McpExePath), "Mcp_CopiedVsCode");

    private void OnPrepareChatGptSetup(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(McpExePath))
        {
            McpStatusText.Text = L["Mcp_ExeMissing"];
            return;
        }
        try
        {
            var root = Path.Combine(DataFolder, "chatgpt-marketplace");
            var command = McpSetup.PrepareChatGptMarketplace(root, McpExePath);
            Clipboard.SetText(command);
            McpStatusText.Text = L["Mcp_CopiedChatGpt"];
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            McpStatusText.Text = L["Mcp_ClipboardBusy"];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            McpStatusText.Text = L["Mcp_ChatGptSetupFailed"];
        }
    }

    private void CopySetup(string json, string doneKey)
    {
        if (!File.Exists(McpExePath))
        {
            McpStatusText.Text = L["Mcp_ExeMissing"];
            return;
        }
        try
        {
            Clipboard.SetText(json);
            McpStatusText.Text = L[doneKey];
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            McpStatusText.Text = L["Mcp_ClipboardBusy"];
        }
    }

    /// <summary>
    /// Runs one image request from Kolinsky.Mcp.exe on the UI thread. Error texts are English
    /// because they go to the AI app, not to the person looking at this window.
    /// </summary>
    private async Task<PipeMessage> GenerateForMcpAsync(ImageRequest request, string client, CancellationToken ct)
    {
        static PipeMessage Fail(string text) => new() { Type = McpPipe.Error, Error = text };

        var options = request.ToOptions(out var errors);
        if (options == null) return Fail(string.Join(" ", errors));
        if (_updating) return Fail("Kolinsky is installing an update. Try again in a minute.");

        if (_bridge == null)
        {
            await Task.WhenAny(_browserReady.Task, Task.Delay(TimeSpan.FromSeconds(45), ct));
            if (_bridge == null || !_browserReady.Task.IsCompletedSuccessfully || !_browserReady.Task.Result)
                return Fail("Kolinsky couldn't start its built-in browser. Open the Kolinsky window to see the error.");
        }
        if (_bridge.IsBusy || _cts != null || _batchCts != null)
            return Fail("Kolinsky is already making an image. Try again when it finishes.");

        var wait = _throttle.TimeUntilAllowed();
        if (wait > TimeSpan.Zero)
            return Fail(wait > TimeSpan.FromMinutes(1)
                ? $"Kolinsky's hourly limit of {_settings.MaxPerHour} images is reached. The next image can be made in {Math.Ceiling(wait.TotalMinutes)} minutes."
                : $"Wait {Math.Ceiling(wait.TotalSeconds)} seconds before the next image.");

        _mcpClient = client;
        try
        {
            var (outcome, item, detail) = await RunGenerationAsync(options, ct);
            return outcome switch
            {
                Outcome.Done when item != null => new PipeMessage
                {
                    Type = McpPipe.Result,
                    Image = new ImageReply
                    {
                        HistoryId = item.Id,
                        FilePath = _history.PathOf(item),
                        Seed = item.Seed,
                        RemoteUrl = item.RemoteUrl,
                    },
                },
                Outcome.TimedOut => FailTimedOut(),
                Outcome.Cancelled => Fail("The image was cancelled in Kolinsky."),
                Outcome.Failed => Fail($"The image page refused the request: {detail ?? "no reason given"}."),
                _ => Fail($"Kolinsky couldn't make the image: {detail ?? "unknown error"}."),
            };
        }
        finally
        {
            _mcpClient = null;
        }

        PipeMessage FailTimedOut()
        {
            BringToFront();
            return Fail("The image page didn't answer in time. It may be asking to confirm you're human: " +
                        "finish the check in the Kolinsky window, then try again.");
        }
    }

    private void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        _batchCts?.Cancel();
        _cts?.Cancel();
        _bridge?.Cancel();
    }

    private void SetBusy(bool busy)
    {
        // Between the images of a batch the controls stay locked until the batch ends.
        var locked = busy || _batchCts != null;
        GenerateButton.IsEnabled = !locked && _bridge != null && !_updating;
        CancelButton.IsEnabled = locked;
        ModeBox.IsEnabled = !locked;
        BatchBox.IsEnabled = !locked;
        Busy.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;
        if (busy)
        {
            _startedAt = DateTime.Now;
            _autoOpenedBrowser = false;
            OnClockTick(null, EventArgs.Empty);
            _clock.Start();
        }
        else
        {
            _clock.Stop();
        }
    }

    private void OnClockTick(object? sender, EventArgs e)
    {
        var seconds = (int)(DateTime.Now - _startedAt).TotalSeconds;
        if (seconds >= AutoShowBrowserAfterSeconds && !_browserOpen && !_autoOpenedBrowser)
        {
            _autoOpenedBrowser = true;
            SetBrowserOpen(true);
            // An AI app or the comic window is waiting and the page may need a human: show this window.
            if (_mcpClient != null || _comicRunning) BringToFront();
        }
        SetStatus(_autoOpenedBrowser && seconds < AutoShowBrowserAfterSeconds + 10
            ? L["Status_CheckBrowser"]
            : _mcpClient != null
                ? L.Format("Mcp_Generating", _mcpClient, seconds)
                : BatchText(L.Format("Status_Generating", seconds)));
    }

    /// <summary>Puts "Image 2 of 4:" in front of a status line while a batch runs.</summary>
    private string BatchText(string text) =>
        _batch is { } b ? L.Format("Batch_Progress", b.Index, b.Count, text) : text;

    // ---------- preview actions ----------

    private void ShowRow(HistoryRow? row)
    {
        _current = row;
        var image = row == null ? null : ImageFiles.Load(row.FullPath);
        Preview.Source = image;
        EmptyText.Visibility = image == null ? Visibility.Visible : Visibility.Collapsed;
        SaveButton.IsEnabled = image != null;
        CopyButton.IsEnabled = image != null;
        CopyLinkButton.IsEnabled = !string.IsNullOrEmpty(row?.Item.RemoteUrl);
        FavoriteButton.IsEnabled = row != null;
        StickerButton.IsEnabled = image != null && !_makingSticker;
        ShowFavoriteState();
    }

    /// <summary>Makes the star button match the image shown.</summary>
    private void ShowFavoriteState()
    {
        var favorite = _current?.IsFavorite == true;
        FavoriteButton.Tag = favorite ? "\uE735" : "\uE734"; // filled or empty star
        FavoriteButton.SetBinding(ContentProperty, FavoriteText(favorite));
    }

    private static Binding FavoriteText(bool favorite) =>
        new(favorite ? "[FavoriteRemove]" : "[FavoriteAdd]") { Source = Loc.Instance };

    private void OnHistorySelected(object sender, SelectionChangedEventArgs e) =>
        ShowRow(HistoryList.SelectedItem as HistoryRow);

    private void OnSaveAs(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        var ext = Path.GetExtension(_current.FullPath);
        var dialog = new SaveFileDialog
        {
            FileName = SafeFileName(_current.Item.Prompt) + ext,
            Filter = $"Image (*{ext})|*{ext}|All files (*.*)|*.*",
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            // Saving over the history file itself would gain nothing and could fail half way.
            if (!string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(_current.FullPath), StringComparison.OrdinalIgnoreCase))
                File.Copy(_current.FullPath, dialog.FileName, overwrite: true);
            SetStatus(L["Status_Saved"]);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus(L.Format("Status_SaveFailed", ex.Message));
        }
    }

    private async void OnSaveSticker(object sender, RoutedEventArgs e)
    {
        if (_current is not { } row || _makingSticker) return;
        _makingSticker = true;
        StickerButton.IsEnabled = false;
        try
        {
            // The first start of the browser may still be going on.
            if (!await _browserReady.Task || Browser.CoreWebView2 == null)
            {
                SetStatus(L["Status_InitFailed"]);
                return;
            }
            SetStatus(L["Status_StickerMaking"]);
            var sticker = await StickerMaker.MakeAsync(
                Browser.CoreWebView2.Environment,
                new System.Windows.Interop.WindowInteropHelper(this).Handle,
                Path.Combine(AppContext.BaseDirectory, "Web"),
                await File.ReadAllBytesAsync(row.FullPath));

            var dialog = new SaveFileDialog
            {
                FileName = SafeFileName(row.Item.Prompt) + "-sticker" + WhatsAppSticker.Extension,
                Filter = $"WhatsApp sticker (*{WhatsAppSticker.Extension})|*{WhatsAppSticker.Extension}",
            };
            if (dialog.ShowDialog(this) != true)
            {
                SetStatus(L["Status_Ready"]);
                return;
            }
            await File.WriteAllBytesAsync(dialog.FileName, sticker);
            SetStatus(L["Status_StickerSaved"]);
        }
        catch (StickerException ex)
        {
            SetStatus(ex.Reason switch
            {
                "opaque" => L["Status_StickerOpaque"],
                "too_big" => L["Status_StickerTooBig"],
                _ => L["Status_StickerFailed"],
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus(L.Format("Status_SaveFailed", ex.Message));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus(L["Status_StickerFailed"]);
        }
        finally
        {
            _makingSticker = false;
            StickerButton.IsEnabled = Preview.Source != null;
        }
    }

    private void OnCopyImage(object sender, RoutedEventArgs e)
    {
        if (Preview.Source is BitmapSource bmp) CopyToClipboard(() => Clipboard.SetImage(bmp));
    }

    private void OnCopyLink(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_current?.Item.RemoteUrl))
        {
            var url = _current.Item.RemoteUrl;
            CopyToClipboard(() => Clipboard.SetText(url));
        }
    }

    /// <summary>The clipboard can be held by another program for a moment; say so instead of showing an error box.</summary>
    private void CopyToClipboard(Action copy)
    {
        try
        {
            copy();
            SetStatus(L["Status_Copied"]);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            SetStatus(L["Status_ClipboardBusy"]);
        }
    }

    private void OnOpenGitHub(object sender, RoutedEventArgs e) =>
        StartShell(new ProcessStartInfo("https://github.com/saa-999/Kolinsky") { UseShellExecute = true });

    private void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        var args = _current != null && File.Exists(_current.FullPath)
            ? $"/select,\"{_current.FullPath}\""
            : $"\"{_history.Folder}\"";
        StartShell(new ProcessStartInfo("explorer.exe", args) { UseShellExecute = true });
    }

    private void StartShell(ProcessStartInfo info)
    {
        try { Process.Start(info); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            SetStatus(L.Format("Status_OpenFailed", ex.Message));
        }
    }

    // Drag the preview image out to a folder, a chat or an editor.
    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e) => _dragStart = e.GetPosition(Preview);

    private void OnPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _dragStart is not { } start) return;
        var moved = e.GetPosition(Preview) - start;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        _dragStart = null;
        if (_current == null || !File.Exists(_current.FullPath)) return;

        var data = new DataObject(DataFormats.FileDrop, new[] { _current.FullPath });
        if (Preview.Source is BitmapSource bmp) data.SetImage(bmp);
        DragDrop.DoDragDrop(Preview, data, DragDropEffects.Copy);
    }

    // ---------- keyboard ----------

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (_chatOpen) return; // these shortcuts are for the image view, and the chat page has its own
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if (ctrl && !shift && e.Key == Key.S && SaveButton.IsEnabled)
        {
            e.Handled = true;
            OnSaveAs(sender, e);
        }
        else if (ctrl && shift && e.Key == Key.C && CopyButton.IsEnabled)
        {
            e.Handled = true;
            OnCopyImage(sender, e);
        }
        else if (e.Key == Key.Escape && CancelButton.IsEnabled)
        {
            e.Handled = true;
            OnCancel(sender, e);
        }
    }

    private void OnHistoryKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && HistoryList.SelectedItem is HistoryRow)
        {
            e.Handled = true;
            OnDeleteItem(sender, e);
        }
        else if (e.Key == Key.Enter && HistoryList.SelectedItem is HistoryRow)
        {
            e.Handled = true;
            OnOpenImage(sender, e);
        }
    }

    // ---------- history actions ----------

    private void OnUseSettings(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is HistoryRow row) ApplyOptions(row.Item.ToOptions());
    }

    /// <summary>Same description and settings with a new random seed, so the result is a fresh take.</summary>
    private async void OnMakeAnother(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is not HistoryRow row) return;
        var options = row.Item.ToOptions();
        options.Seed = null;
        ApplyOptions(options);
        if (GenerateButton.IsEnabled) await GenerateAsync();
    }

    private void OnCopyPrompt(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is HistoryRow { Prompt.Length: > 0 } row)
            CopyToClipboard(() => Clipboard.SetText(row.Prompt));
    }

    private void OnOpenImage(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is HistoryRow row && File.Exists(row.FullPath))
            StartShell(new ProcessStartInfo(row.FullPath) { UseShellExecute = true });
    }

    private void OnHistoryDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Only a double-click on an image, not on the scroll bar or the empty space below the list.
        if (ItemsControl.ContainerFromElement(HistoryList, e.OriginalSource as DependencyObject) is ListBoxItem)
            OnOpenImage(sender, e);
    }

    private void OnHistorySearchChanged(object sender, TextChangedEventArgs e)
    {
        CollectionViewSource.GetDefaultView(_rows).Refresh();
        HistoryEmptyText.SetBinding(TextBlock.TextProperty,
            new Binding(HistorySearchBox.Text.Trim().Length > 0 ? "[HistoryNoMatch]" : "[HistoryEmpty]") { Source = Loc.Instance });
    }

    private void OnHistoryMenuOpened(object sender, RoutedEventArgs e) =>
        FavoriteMenuItem.SetBinding(HeaderedItemsControl.HeaderProperty,
            FavoriteText((HistoryList.SelectedItem as HistoryRow)?.IsFavorite == true));

    private void OnToggleFavorite(object sender, RoutedEventArgs e)
    {
        if (_current is not { } row) return;
        try
        {
            _history.SetFavorite(row.Item, !row.IsFavorite);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus(L.Format("Status_FavoriteFailed", ex.Message));
            return;
        }
        row.RefreshFavorite();
        ShowFavoriteState();
        SetStatus(L[row.IsFavorite ? "Status_FavoriteAdded" : "Status_FavoriteRemoved"]);
    }

    /// <summary>Drops the rows whose images the history just deleted to stay within its limit.</summary>
    private void RemoveTrimmedRows()
    {
        var kept = _history.Items.Select(i => i.Id).ToHashSet();
        for (var i = _rows.Count - 1; i >= 0; i--)
            if (!kept.Contains(_rows[i].Item.Id)) _rows.RemoveAt(i);
    }

    private void OnDeleteItem(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is not HistoryRow row) return;
        if (row.IsFavorite && MessageBox.Show(this, L["DeleteFavoriteConfirm"], "Kolinsky", MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        ShowRow(null);
        _rows.Remove(row);
        _history.Remove(row.Item);
    }

    private void OnClearHistory(object sender, RoutedEventArgs e)
    {
        if (_rows.Count == 0) return;
        var favorites = _rows.Count(r => r.IsFavorite);
        if (favorites == _rows.Count)
        {
            SetStatus(L["Status_OnlyFavorites"]);
            return;
        }
        var question = favorites == 0 ? L["ClearConfirm"] : L.Format("ClearConfirmKeep", _rows.Count - favorites, favorites);
        if (MessageBox.Show(this, question, "Kolinsky", MessageBoxButton.YesNo, MessageBoxImage.Question)
            != MessageBoxResult.Yes) return;
        ShowRow(null);
        HistoryList.SelectedItem = null;
        for (var i = _rows.Count - 1; i >= 0; i--)
            if (!_rows[i].IsFavorite) _rows.RemoveAt(i);
        _history.Clear();
    }

    // ---------- top bar ----------

    private async void OnModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loadingUi || ModeBox.SelectedItem is not Choice choice) return;
        var mode = Enum.Parse<BridgeMode>(choice.Key);
        if (mode == _settings.Mode) return;
        _settings.Mode = mode;
        SaveSettings();
        if (_bridge == null) return;
        SetStatus(L["Status_Starting"]);
        try
        {
            await _bridge.SwitchModeAsync(mode);
            SetStatus(L["Status_Ready"]);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus(L.Format("Status_Error", ex.Message));
        }
    }

    private void OnToggleBrowser(object sender, RoutedEventArgs e)
    {
        _autoOpenedBrowser = false;
        SetBrowserOpen(!_browserOpen);
    }

    private void SetBrowserOpen(bool open)
    {
        _browserOpen = open;
        BrowserRow.Height = new GridLength(open ? BrowserOpenHeight : 1);
        BrowserButton.SetBinding(ContentProperty, new System.Windows.Data.Binding(open ? "[HideBrowser]" : "[ShowBrowser]")
        {
            Source = Loc.Instance,
        });
        _ = _bridge?.SetBrowserVisibleAsync(open);
    }

    // ---------- chat ----------

    private async void OnToggleChat(object sender, RoutedEventArgs e)
    {
        _chatOpen = !_chatOpen;
        ImagesView.Visibility = _chatOpen ? Visibility.Collapsed : Visibility.Visible;
        ChatPanel.Visibility = _chatOpen ? Visibility.Visible : Visibility.Collapsed;
        ChatButton.Tag = _chatOpen ? "\uEB9F" : "\uE8BD";
        ChatButton.SetBinding(ContentProperty, new Binding(_chatOpen ? "[ShowImages]" : "[ShowChat]") { Source = Loc.Instance });
        if (_chatOpen)
        {
            await StartChatAsync();
        }
        else if (ImproveSteps.Visibility == Visibility.Visible)
        {
            // Back from improving a description: with the idea selected, pasting the answer replaces it.
            ImproveSteps.Visibility = Visibility.Collapsed;
            PromptBox.Focus();
            PromptBox.SelectAll();
        }
    }

    /// <summary>
    /// Copies the idea with a ready request and opens the chat. The user pastes, sends and copies the
    /// answer: the app doesn't touch the chat page.
    /// </summary>
    private void OnImproveDescription(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PromptBox.Text))
        {
            SetStatus(L["Err_prompt_required"]);
            PromptBox.Focus();
            return;
        }
        try
        {
            Clipboard.SetText(DescriptionRequest.For(PromptBox.Text));
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            SetStatus(L["Status_ClipboardBusy"]);
            return;
        }
        ImproveSteps.Visibility = Visibility.Visible;
        OnToggleChat(sender, e);
    }

    /// <summary>Starts the chat browser on first use, so people who never open the chat never load its page.</summary>
    private async Task StartChatAsync()
    {
        if (_chat == null)
        {
            _chat = new ChatView(ChatBrowser);
            _chat.OutsideLink += (_, url) => StartShell(new ProcessStartInfo(url) { UseShellExecute = true });
            _chat.Loaded += (_, ok) =>
            {
                // While an image is being made the status line belongs to it.
                if (_chatOpen && _cts == null && _batchCts == null)
                    SetStatus(L[ok ? "Status_Ready" : "Chat_LoadFailed"]);
            };
        }
        try { await _chat.StartAsync(Path.Combine(DataFolder, "webview")); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            SetStatus(L["Status_InitFailed"] + " (" + ex.Message + ")");
        }
    }

    private async void OnReloadChat(object sender, RoutedEventArgs e)
    {
        await StartChatAsync();
        _chat?.Reload();
    }

    private void OnOpenChatOutside(object sender, RoutedEventArgs e) =>
        StartShell(new ProcessStartInfo(ChatPage.Url) { UseShellExecute = true });

    private void OnToggleLanguage(object sender, RoutedEventArgs e)
    {
        L.Language = L.IsArabic ? "en" : "ar";
        _settings.Language = L.Language;
        FillChoices();
        RefreshUpdateTexts();
        ApplyMcpState();
        SaveSettings();
    }

    private void OnGuidanceChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (GuidanceValue != null)
            GuidanceValue.Text = e.NewValue.ToString("0.#", CultureInfo.InvariantCulture);
    }

    private void OnRandomSeedChanged(object sender, RoutedEventArgs e)
    {
        if (SeedBox == null) return;
        SeedBox.IsEnabled = RandomSeedBox.IsChecked != true;
        if (SeedBox.IsEnabled && SeedBox.Text.Length == 0)
            SeedBox.Text = Random.Shared.Next(1, int.MaxValue).ToString(CultureInfo.InvariantCulture);
    }

    // ---------- helpers ----------

    /// <summary>Uses Assets\app.ico as the window icon once the logo is added.</summary>
    private void LoadLogo()
    {
        HeaderLogo.Source = ImageFiles.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "logo.png"));
        HeaderLogo.Visibility = HeaderLogo.Source == null ? Visibility.Collapsed : Visibility.Visible;

        var icon = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        if (!File.Exists(icon)) return;
        try { Icon = BitmapFrame.Create(new Uri(icon, UriKind.Absolute)); }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException) { }
    }

    /// <summary>The app was first called Rassam; keep its saved images and settings.</summary>
    private static void MoveOldData()
    {
        var oldFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Rassam");
        if (Directory.Exists(DataFolder) || !Directory.Exists(oldFolder)) return;
        try { Directory.Move(oldFolder, DataFolder); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private void SetStatus(string text)
    {
        StatusText.Text = text;
        _comic?.ShowProgress(text);
    }

    private void SaveSettings()
    {
        try { _settings.Save(SettingsPath); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    internal static string SafeFileName(string? prompt)
    {
        var name = new string((prompt ?? "").Take(50).Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
        return name.Length == 0 ? "image" : name;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!CloseComic())
        {
            e.Cancel = true;
            return;
        }
        _batchCts?.Cancel();
        _cts?.Cancel();
        var current = ReadOptionsQuietly();
        if (current != null) _settings.LastOptions = current;
        SaveSettings();
        _mcp?.Dispose();
        _bridge?.Dispose();
        _updater.Dispose();
    }

    private GenerationOptions? ReadOptionsQuietly()
    {
        var o = new GenerationOptions
        {
            Prompt = PromptBox.Text,
            NegativePrompt = NegativeBox.Text,
            StyleKey = (StyleBox.SelectedItem as StyleTile)?.Key ?? StylePresets.NoneKey,
            Resolution = ResolutionBox.SelectedItem as string ?? "512x768",
            GuidanceScale = GuidanceSlider.Value,
            RemoveBackground = RemoveBgBox.IsChecked == true,
        };
        if (RandomSeedBox.IsChecked != true &&
            long.TryParse(SeedBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var s) && s >= 0)
            o.Seed = s;
        return o;
    }
}
