using System.Net.Http;
using System.Text.Json;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Kolinsky.Core;

namespace Kolinsky.Services;

/// <summary>
/// Drives the image page inside a WebView2 browser and hands back finished images.
/// Only one image is made at a time.
/// </summary>
public sealed class PerchanceBridge : IDisposable
{
    public const string LocalHost = "kolinsky.local";
    private static readonly Uri HostPage = new($"https://{LocalHost}/host.html");

    // Added to every page. In "direct" mode the image page is the top page, so its
    // result message lands on the top window; this passes it on to the app.
    private const string DirectListenerScript = """
        (function () {
          if (window.top !== window) return;
          if (!/(^|\.)perchance\.org$/i.test(location.hostname)) return;
          window.addEventListener("message", function (e) {
            var d = e.data;
            if (typeof d === "string") { try { d = JSON.parse(d); } catch (_) { return; } }
            if (!d || d.api !== "perchance-image-api" || !d.result) return;
            try { window.chrome.webview.postMessage(JSON.stringify({ api: d.api, result: d.result })); } catch (_) { }
          });
        })();
        """;

    // Reads a frame's text, in case the page prints the JSON answer instead of sending a message.
    private const string ReadTextScript = "(document.body && document.body.innerText || '').slice(0, 200000)";

    // A 768x768 PNG is well under 2 MB; anything this big is not one of the page's images.
    private const int MaxImageBytes = 50 * 1024 * 1024;

    private readonly WebView2 _view;
    private readonly string _webFolder;
    private readonly HttpClient _http;
    private readonly List<CoreWebView2Frame> _frames = new();
    private readonly DispatcherTimer _pollTimer;

    private TaskCompletionSource<bool>? _hostReady;
    private TaskCompletionSource<GenerationResult>? _pending;
    private string? _pendingId;
    private ulong? _pageNavigationId; // Direct mode: the navigation that opened the image page for _pendingId
    private bool _visible;

    public PerchanceBridge(WebView2 view, string webFolder)
    {
        _view = view;
        _webFolder = webFolder;
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(60), MaxResponseContentBufferSize = MaxImageBytes };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd($"Kolinsky/{Updater.CurrentVersion.ToString(3)} (+desktop)");
        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _pollTimer.Tick += async (_, _) => await PollFramesAsync();
    }

    public BridgeMode Mode { get; private set; } = BridgeMode.Embedded;
    public bool IsBusy => _pending != null;

    /// <summary>Short notes about what the browser is doing, for the status line.</summary>
    public event EventHandler<string>? Log;

    public async Task InitializeAsync(string userDataFolder, BridgeMode mode)
    {
        var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
        await _view.EnsureCoreWebView2Async(env);
        var core = _view.CoreWebView2;

        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;
        core.SetVirtualHostNameToFolderMapping(LocalHost, _webFolder, CoreWebView2HostResourceAccessKind.DenyCors);

        core.WebMessageReceived += OnWebMessageReceived;
        core.NewWindowRequested += (_, e) => e.Handled = true; // no pop-up windows
        core.FrameCreated += OnFrameCreated;
        core.NavigationStarting += OnNavigationStarting;
        core.NavigationCompleted += OnNavigationCompleted;
        await core.AddScriptToExecuteOnDocumentCreatedAsync(DirectListenerScript);

        await SwitchModeAsync(mode);
    }

    public async Task SwitchModeAsync(BridgeMode mode)
    {
        Cancel();
        Mode = mode;
        if (mode == BridgeMode.Embedded)
        {
            _hostReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _view.CoreWebView2.Navigate(HostPage.ToString());
            await WithTimeout(_hostReady.Task, TimeSpan.FromSeconds(20));
            await RunHostScriptAsync("window.kolinsky.warmUp()");
            await RunHostScriptAsync($"window.kolinsky.setVisible({(_visible ? "true" : "false")})");
            Log?.Invoke(this, "warming");
        }
        else
        {
            // Open perchance.org once so its protection check knows this browser.
            _view.CoreWebView2.Navigate(PerchanceEndpoint.WarmUpUrl);
        }
    }

    public async Task SetBrowserVisibleAsync(bool visible)
    {
        _visible = visible;
        if (Mode == BridgeMode.Embedded)
            await RunHostScriptAsync($"window.kolinsky.setVisible({(visible ? "true" : "false")})");
    }

    /// <summary>Makes one image. Throws <see cref="TimeoutException"/> or <see cref="OperationCanceledException"/>.</summary>
    public async Task<GenerationResult> GenerateAsync(GenerationOptions options, TimeSpan timeout, CancellationToken ct)
    {
        if (_pending != null) throw new InvalidOperationException("An image is already being made.");

        var id = Guid.NewGuid().ToString("N")[..12];
        _pendingId = id;
        _pending = new TaskCompletionSource<GenerationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = _pending.Task;

        try
        {
            if (Mode == BridgeMode.Embedded)
            {
                var query = JsonSerializer.Serialize(options.ToQueryString(id));
                await RunHostScriptAsync($"window.kolinsky.generate({query}, {JsonSerializer.Serialize(id)})");
            }
            else
            {
                lock (_frames) _frames.Clear();
                _pageNavigationId = null;
                _view.CoreWebView2.Navigate(options.ToPageUri(id).ToString());
                _pollTimer.Start();
            }

            using var reg = ct.Register(() => _pending?.TrySetCanceled(ct));
            return await WithTimeout(task, timeout);
        }
        finally
        {
            _pollTimer.Stop();
            if (Mode == BridgeMode.Embedded && _pendingId != null)
                _ = RunHostScriptAsync($"window.kolinsky.cancel({JsonSerializer.Serialize(_pendingId)})");
            _pending = null;
            _pendingId = null;
            _pageNavigationId = null;
        }
    }

    /// <summary>Downloads (or decodes) the finished image.</summary>
    public async Task<(byte[] Bytes, string Extension)> FetchImageAsync(GenerationResult result, CancellationToken ct)
    {
        if (DataUrl.TryDecode(result.DataUrl, out var bytes, out var mime))
            return (bytes, DataUrl.ExtensionFor(mime));

        if (string.IsNullOrWhiteSpace(result.Url))
            throw new InvalidOperationException("The page said the image is ready but sent no image.");
        if (!PerchanceEndpoint.IsAllowedImageUrl(result.Url))
            throw new InvalidOperationException("The page sent an image address the app does not trust.");

        var data = await _http.GetByteArrayAsync(result.Url, ct);
        var sniffed = DataUrl.SniffMimeType(data);
        if (sniffed.Length == 0)
            throw new InvalidOperationException("The downloaded file is not an image.");
        return (data, DataUrl.ExtensionFor(sniffed));
    }

    public void Cancel()
    {
        _pending?.TrySetCanceled();
        if (Mode == BridgeMode.Direct && _view.CoreWebView2 != null)
            _view.CoreWebView2.Navigate("about:blank");
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!PerchanceEndpoint.IsAllowedMessageSource(e.Source, LocalHost)) return;

        string? json;
        try { json = e.TryGetWebMessageAsString(); }
        catch (ArgumentException) { json = e.WebMessageAsJson; }

        if (json != null && json.Contains("\"type\"", StringComparison.Ordinal))
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("type", out var type))
                {
                    switch (type.GetString())
                    {
                        case "ready": _hostReady?.TrySetResult(true); return;
                        case "warmup": Log?.Invoke(this, "warmed"); return;
                    }
                }
            }
            catch (JsonException) { }
        }

        var result = GenerationResult.TryParseMessage(json);
        if (result != null) Deliver(result);
    }

    private void Deliver(GenerationResult result)
    {
        if (_pending == null) return;
        // Ignore answers that belong to an older request.
        if (result.Id != null && _pendingId != null && result.Id != _pendingId) return;
        _pending.TrySetResult(result with { Id = _pendingId });
    }

    // Direct mode: if the page sends the browser straight to the finished image, take it.
    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (_pending == null || Mode != BridgeMode.Direct) return;
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri)) return;
        if (PerchanceEndpoint.IsPerchanceHost(uri.Host))
        {
            if (_pendingId != null && e.Uri.Contains(_pendingId, StringComparison.Ordinal))
                _pageNavigationId = e.NavigationId;
            return;
        }
        if (!PerchanceEndpoint.IsAllowedImageUrl(e.Uri)) return;
        e.Cancel = true;
        Deliver(new GenerationResult(_pendingId, true, e.Uri, null, null, null));
    }

    // Direct mode: report a page that could not load at once, instead of waiting for the timeout.
    private void OnNavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
    {
        if (_pending == null || Mode != BridgeMode.Direct || e.IsSuccess) return;
        // Only the image page's own navigation counts. Starting it aborts any page still loading
        // (such as the warm-up visit right after start), and that abort is not a failure.
        if (e.NavigationId != _pageNavigationId) return;
        if (e.WebErrorStatus is CoreWebView2WebErrorStatus.OperationCanceled
            or CoreWebView2WebErrorStatus.Unknown) return;
        Deliver(new GenerationResult(_pendingId, false, null, null, null,
            "page did not load (" + e.WebErrorStatus + ")"));
    }

    private void OnFrameCreated(object? sender, CoreWebView2FrameCreatedEventArgs e)
    {
        var frame = e.Frame;
        lock (_frames) _frames.Add(frame);
        frame.Destroyed += (_, _) => { lock (_frames) _frames.Remove(frame); };
    }

    // Fallback for direct mode: look for a printed JSON answer in the page's frames.
    private async Task PollFramesAsync()
    {
        if (_pending == null || Mode != BridgeMode.Direct) return;

        var sources = new List<Func<Task<string>>> { () => _view.CoreWebView2.ExecuteScriptAsync(ReadTextScript) };
        lock (_frames)
            sources.AddRange(_frames.Select(f => (Func<Task<string>>)(() => f.ExecuteScriptAsync(ReadTextScript))));

        foreach (var read in sources)
        {
            string raw;
            try { raw = await read(); }
            catch (Exception) { continue; } // frame went away

            string? text;
            try { text = JsonSerializer.Deserialize<string>(raw); }
            catch (JsonException) { continue; }
            if (string.IsNullOrWhiteSpace(text)) continue;

            var result = TryReadPrintedAnswer(text.Trim());
            if (result != null)
            {
                Deliver(result);
                return;
            }
        }
    }

    private static GenerationResult? TryReadPrintedAnswer(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start) return null;
        var json = text[start..(end + 1)];

        var asMessage = GenerationResult.TryParseMessage(json);
        if (asMessage != null) return asMessage;

        // Plain { ok, url, seed, ... } object.
        var wrapped = $$"""{"api":"{{PerchanceEndpoint.ApiTag}}","result":{{json}}}""";
        var r = GenerationResult.TryParseMessage(wrapped);
        if (r == null) return null;
        if (r.Ok && (r.Url != null || r.DataUrl != null)) return r;
        if (!r.Ok && r.Error != null) return r;
        return null;
    }

    private async Task RunHostScriptAsync(string script)
    {
        if (_view.CoreWebView2 == null) return;
        try { await _view.CoreWebView2.ExecuteScriptAsync(script); }
        catch (Exception ex) { Log?.Invoke(this, "script-error: " + ex.Message); }
    }

    // WaitAsync stops its timer as soon as the task finishes, so a long limit leaves nothing running behind.
    private static Task<T> WithTimeout<T>(Task<T> task, TimeSpan timeout) => task.WaitAsync(timeout);

    public void Dispose()
    {
        _pollTimer.Stop();
        _http.Dispose();
    }
}
