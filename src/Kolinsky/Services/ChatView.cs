using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Kolinsky.Core;

namespace Kolinsky.Services;

/// <summary>
/// Shows the Perchance chat page in its own WebView2. The user chats on the page directly;
/// this class only keeps other sites and pop-ups out of the view.
/// </summary>
public sealed class ChatView
{
    private readonly WebView2 _view;
    private bool _started;

    public ChatView(WebView2 view) => _view = view;

    /// <summary>The page finished loading: true when it worked.</summary>
    public event EventHandler<bool>? Loaded;

    /// <summary>The user clicked a link that belongs in their own browser.</summary>
    public event EventHandler<string>? OutsideLink;

    /// <summary>Starts the browser and opens the page the first time; later calls do nothing.</summary>
    /// <param name="userDataFolder">
    /// The same folder the image browser uses, so a human check passed in one counts in the other.
    /// </param>
    public async Task StartAsync(string userDataFolder)
    {
        if (_started) return;
        _started = true;
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await _view.EnsureCoreWebView2Async(env);
        }
        catch
        {
            _started = false; // let the user try again
            throw;
        }

        var core = _view.CoreWebView2;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;

        core.NavigationStarting += (_, e) =>
        {
            var action = ChatPage.ForNavigation(e.Uri, e.IsUserInitiated);
            if (action == ChatLinkAction.Stay) return;
            e.Cancel = true;
            if (action == ChatLinkAction.OpenOutside) OutsideLink?.Invoke(this, e.Uri);
        };
        core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (ChatPage.ForNewWindow(e.Uri, e.IsUserInitiated) == ChatLinkAction.OpenOutside)
                OutsideLink?.Invoke(this, e.Uri);
        };
        // The chat needs no camera, microphone, location or notifications, and ads must not ask for them.
        core.PermissionRequested += (_, e) =>
        {
            if (e.PermissionKind != CoreWebView2PermissionKind.ClipboardRead)
                e.State = CoreWebView2PermissionState.Deny;
        };
        core.NavigationCompleted += (_, e) =>
        {
            // A link we sent outside, or a reload pressed twice, ends as "cancelled"; the page is still fine.
            if (!e.IsSuccess && e.WebErrorStatus is CoreWebView2WebErrorStatus.OperationCanceled
                    or CoreWebView2WebErrorStatus.ConnectionAborted) return;
            Loaded?.Invoke(this, e.IsSuccess);
        };
        core.Navigate(ChatPage.Url);
    }

    /// <summary>Opens the chat page again, for when it is stuck or did not load.</summary>
    public void Reload() => _view.CoreWebView2?.Navigate(ChatPage.Url);
}
