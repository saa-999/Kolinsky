using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Kolinsky.Core;

namespace Kolinsky.Services;

/// <summary>The translation couldn't be made. The message says why, in English.</summary>
public sealed class TranslationException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Translates Arabic descriptions to English with Mozilla's open translation model, which comes with
/// the app. It runs in Web\translate\translate.html, opened in a separate hidden view for as long as
/// it takes, because the loaded model needs a few hundred MB of memory. The text never leaves the computer.
/// </summary>
public sealed class ArabicTranslator(string webFolder)
{
    private const string Page = $"https://{PerchanceBridge.LocalHost}/translate/translate.html";
    private const int MaxRemembered = 200;

    // Loading takes a second or two; a slow disk or an old PC needs more.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    // The images of a batch, and another try of the same description, don't load the model again.
    private readonly Dictionary<string, string> _done = new();

    /// <summary>
    /// Returns the texts in the same order. Texts that aren't Arabic come back unchanged. Passing many
    /// texts at once is much faster than one call for each.
    /// </summary>
    /// <param name="environment">The environment of the browser that is already running.</param>
    /// <param name="window">The window that owns the hidden view.</param>
    /// <exception cref="TranslationException">The translator didn't work on this computer.</exception>
    /// <exception cref="OperationCanceledException">Cancelled through <paramref name="ct"/>.</exception>
    public async Task<IReadOnlyList<string>> ToEnglishAsync(
        CoreWebView2Environment environment, IntPtr window, IReadOnlyList<string> texts, CancellationToken ct)
    {
        var english = new Dictionary<string, string>();
        foreach (var text in texts)
            if (_done.TryGetValue(text, out var known)) english[text] = known;

        var missing = texts.Where(t => ArabicText.IsArabic(t) && !english.ContainsKey(t)).Distinct().ToList();
        if (missing.Count > 0)
        {
            var answers = await AskPageAsync(environment, window, missing.Select(ArabicText.Prepare).ToList(), ct);
            if (_done.Count + missing.Count > MaxRemembered) _done.Clear();
            for (var i = 0; i < missing.Count; i++)
                english[missing[i]] = _done[missing[i]] = answers[i];
        }
        return texts.Select(t => english.GetValueOrDefault(t, t)).ToList();
    }

    private async Task<List<string>> AskPageAsync(
        CoreWebView2Environment environment, IntPtr window, List<string> texts, CancellationToken ct)
    {
        CoreWebView2Controller? controller = null;
        try
        {
            controller = await environment.CreateCoreWebView2ControllerAsync(window);
            controller.IsVisible = false;
            var core = controller.CoreWebView2;
            core.SetVirtualHostNameToFolderMapping(PerchanceBridge.LocalHost, webFolder, CoreWebView2HostResourceAccessKind.DenyCors);

            var loaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var answered = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            core.NavigationCompleted += (_, e) => loaded.TrySetResult(e.IsSuccess);
            core.WebMessageReceived += (_, e) => answered.TrySetResult(e.TryGetWebMessageAsString());
            core.ProcessFailed += (_, e) =>
                answered.TrySetException(new TranslationException($"The translator stopped ({e.ProcessFailedKind})."));

            core.Navigate(Page);
            if (!await loaded.Task.WaitAsync(Timeout, ct)) throw new TranslationException("The translator page is missing.");

            core.PostWebMessageAsJson(JsonSerializer.Serialize(new { texts }));
            return Read(await answered.Task.WaitAsync(Timeout, ct), texts.Count);
        }
        catch (Exception ex) when (ex is TimeoutException or JsonException or System.Runtime.InteropServices.COMException)
        {
            throw new TranslationException("The translator didn't answer.", ex);
        }
        finally
        {
            controller?.Close();
        }
    }

    private static List<string> Read(string json, int count)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("texts", out var list))
            throw new TranslationException(doc.RootElement.TryGetProperty("error", out var error) ? error.GetString() ?? "" : "");
        var texts = list.EnumerateArray().Select(t => (t.GetString() ?? "").Trim()).ToList();
        if (texts.Count != count || texts.Any(t => t.Length == 0))
            throw new TranslationException("The translator returned nothing.");
        return texts;
    }
}
