namespace Kolinsky.Core;

/// <summary>What the chat view does with an address the page wants to open.</summary>
public enum ChatLinkAction
{
    /// <summary>Load it inside the chat view.</summary>
    Stay,

    /// <summary>Open it in the user's own browser.</summary>
    OpenOutside,

    /// <summary>Do nothing.</summary>
    Block,
}

/// <summary>
/// The chat page the app shows, and the rules for links on it. The page is shown whole, ads included,
/// because the ads pay for the free text AI. The app never types into the page or reads it.
/// </summary>
public static class ChatPage
{
    public const string Url = "https://perchance.org/ai-character-chat";

    /// <summary>For an address that would replace the page inside the chat view.</summary>
    public static ChatLinkAction ForNavigation(string? url, bool userInitiated)
    {
        if (!TryGetWebAddress(url, out var uri)) return ChatLinkAction.Block;
        if (uri.Scheme == Uri.UriSchemeHttps && PerchanceEndpoint.IsPerchanceHost(uri.Host))
            return ChatLinkAction.Stay;
        return userInitiated ? ChatLinkAction.OpenOutside : ChatLinkAction.Block;
    }

    /// <summary>For an address that asks for a new window. Only a real click gets one, in the user's browser.</summary>
    public static ChatLinkAction ForNewWindow(string? url, bool userInitiated) =>
        userInitiated && TryGetWebAddress(url, out _) ? ChatLinkAction.OpenOutside : ChatLinkAction.Block;

    // Only web pages: an address such as file: or ms-settings: must never reach Windows.
    private static bool TryGetWebAddress(string? url, out Uri uri) =>
        Uri.TryCreate(url, UriKind.Absolute, out uri!)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
