using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Kolinsky.Core;

namespace Kolinsky.Services;

/// <summary>Why a sticker couldn't be made: "opaque", "unreadable" or "too_big".</summary>
public sealed class StickerException(string reason) : Exception(reason)
{
    public string Reason { get; } = reason;
}

/// <summary>
/// Turns a cut-out image into a WhatsApp sticker. Windows can read WebP but not write it, so the
/// app's own browser does the encoding: Web\sticker.html, opened in a separate hidden view for as
/// long as it takes. The image never leaves the computer.
/// </summary>
public static class StickerMaker
{
    private const string Page = $"https://{PerchanceBridge.LocalHost}/sticker.html";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <param name="environment">The environment of the browser that is already running.</param>
    /// <param name="window">The window that owns the hidden view.</param>
    /// <exception cref="StickerException">The image can't become a sticker.</exception>
    /// <exception cref="TimeoutException">The browser didn't answer.</exception>
    public static async Task<byte[]> MakeAsync(CoreWebView2Environment environment, IntPtr window, string webFolder, byte[] image)
    {
        var mime = DataUrl.SniffMimeType(image);
        if (mime.Length == 0) throw new StickerException("unreadable");

        var controller = await environment.CreateCoreWebView2ControllerAsync(window);
        try
        {
            controller.IsVisible = false;
            var core = controller.CoreWebView2;
            core.SetVirtualHostNameToFolderMapping(PerchanceBridge.LocalHost, webFolder, CoreWebView2HostResourceAccessKind.DenyCors);

            var loaded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var answered = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            core.NavigationCompleted += (_, e) => loaded.TrySetResult(e.IsSuccess);
            core.WebMessageReceived += (_, e) => answered.TrySetResult(e.TryGetWebMessageAsString());

            core.Navigate(Page);
            if (!await loaded.Task.WaitAsync(Timeout)) throw new StickerException("unreadable");

            core.PostWebMessageAsJson(JsonSerializer.Serialize(new
            {
                dataUrl = $"data:{mime};base64,{Convert.ToBase64String(image)}",
                size = WhatsAppSticker.Size,
                maxBytes = WhatsAppSticker.MaxBytes,
            }));
            return Read(await answered.Task.WaitAsync(Timeout));
        }
        finally
        {
            controller.Close();
        }
    }

    private static byte[] Read(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("error", out var error))
            throw new StickerException(error.GetString() ?? "unreadable");
        if (!DataUrl.TryDecode(doc.RootElement.GetProperty("sticker").GetString(), out var bytes, out _)
            || !WhatsAppSticker.IsValid(bytes))
            throw new StickerException("unreadable");
        return bytes;
    }
}
