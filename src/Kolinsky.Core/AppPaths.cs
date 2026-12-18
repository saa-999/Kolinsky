namespace Kolinsky.Core;

/// <summary>Where Kolinsky keeps its data. Shared by the app and the MCP server.</summary>
public static class AppPaths
{
    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kolinsky");

    public static string SettingsFile => Path.Combine(DataFolder, "settings.json");
    public static string HistoryFolder => Path.Combine(DataFolder, "history");
    public static string WebViewFolder => Path.Combine(DataFolder, "webview");

    /// <summary>Written by the update script when copying the new files fails.</summary>
    public static string UpdateErrorFile => Path.Combine(DataFolder, "update-error.txt");

    /// <summary>Held by the running app, so other processes can tell it is open.</summary>
    public const string AppMutexName = @"Local\Kolinsky.App";

    /// <summary>Command-line switch used when the MCP server starts the app.</summary>
    public const string FromMcpSwitch = "--from-mcp";
}
