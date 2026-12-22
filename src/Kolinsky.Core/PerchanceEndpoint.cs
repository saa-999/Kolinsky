namespace Kolinsky.Core;

/// <summary>Addresses the app talks to. Kept in one place so they are easy to change.</summary>
public static class PerchanceEndpoint
{
    public const string PageUrl = "https://perchance.org/perchance-ai-api";
    public const string WarmUpUrl = "https://perchance.org";
    public const string ApiTag = "perchance-image-api";

    /// <summary>Hosts the app will download a finished image from.</summary>
    private static readonly string[] AllowedImageHosts = { "user.uploads.dev", "perchance.org" };

    /// <summary>Origins whose messages the app accepts.</summary>
    private static readonly string[] AllowedMessageHosts = { "perchance.org" };

    public static bool IsAllowedImageUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && HostMatches(uri.Host, AllowedImageHosts);

    public static bool IsAllowedMessageSource(string? source, string? localHost = null)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return false;
        if (localHost != null && string.Equals(uri.Host, localHost, StringComparison.OrdinalIgnoreCase))
            return true;
        return HostMatches(uri.Host, AllowedMessageHosts);
    }

    /// <summary>True for perchance.org and its subdomains, and not for look-alikes such as notperchance.org.</summary>
    public static bool IsPerchanceHost(string? host) =>
        !string.IsNullOrEmpty(host) && HostMatches(host, AllowedMessageHosts);

    private static bool HostMatches(string host, IEnumerable<string> allowed) =>
        allowed.Any(a => string.Equals(host, a, StringComparison.OrdinalIgnoreCase)
                         || host.EndsWith("." + a, StringComparison.OrdinalIgnoreCase));
}
