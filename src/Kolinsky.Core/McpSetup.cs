using System.Text.Json;
using System.Text.Json.Nodes;

namespace Kolinsky.Core;

/// <summary>Config snippets that tell an MCP client how to start Kolinsky.Mcp.exe.</summary>
public static class McpSetup
{
    public const string ServerKey = "kolinsky";
    public const string ExeName = "Kolinsky.Mcp.exe";

    public const string ChatGptMarketplaceName = "kolinsky-local";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>For Claude Desktop's claude_desktop_config.json.</summary>
    public static string ClaudeDesktop(string exePath) => new JsonObject
    {
        ["mcpServers"] = new JsonObject
        {
            [ServerKey] = new JsonObject { ["command"] = exePath },
        },
    }.ToJsonString(Indented);

    /// <summary>For VS Code's .vscode/mcp.json (or the user-level mcp.json).</summary>
    public static string VsCode(string exePath) => new JsonObject
    {
        ["servers"] = new JsonObject
        {
            [ServerKey] = new JsonObject { ["type"] = "stdio", ["command"] = exePath },
        },
    }.ToJsonString(Indented);

    /// <summary>
    /// Prepares a private ChatGPT Desktop marketplace. It points at the actual installed
    /// MCP executable, not a copied executable that would become stale after an update.
    /// The user registers the marketplace explicitly; no ChatGPT configuration is modified.
    /// </summary>
    public static string PrepareChatGptMarketplace(string root, string exePath)
    {
        root = Path.GetFullPath(root);
        exePath = Path.GetFullPath(exePath);
        if (!File.Exists(exePath))
            throw new FileNotFoundException("The Kolinsky MCP executable is missing.", exePath);

        var pluginFolder = Path.Combine(root, "plugins", ServerKey);
        var marketplaceFolder = Path.Combine(root, ".agents", "plugins");
        Directory.CreateDirectory(pluginFolder);
        Directory.CreateDirectory(marketplaceFolder);

        WriteJson(Path.Combine(pluginFolder, "plugin.json"), new JsonObject
        {
            ["$schema"] = "https://agent-plugins.org/schemas/1.0.0/plugin.schema.json",
            ["name"] = ServerKey,
            ["version"] = "1.0.0",
            ["description"] = "Generate images with your local Kolinsky app and retrieve its image history.",
            ["extensions"] = new JsonObject
            {
                ["com.openai"] = new JsonObject { ["requires_local_executor"] = true },
            },
        });
        WriteJson(Path.Combine(pluginFolder, "mcp.json"), new JsonObject
        {
            ["$schema"] = "https://agent-plugins.org/schemas/1.0.0/mcp.schema.json",
            ["mcpServers"] = new JsonObject
            {
                [ServerKey] = new JsonObject
                {
                    ["type"] = "stdio",
                    ["command"] = exePath,
                    ["cwd"] = Path.GetDirectoryName(exePath),
                },
            },
        });

        // Publish the catalog only after both plugin manifests exist.
        WriteJson(Path.Combine(marketplaceFolder, "marketplace.json"), new JsonObject
        {
            ["name"] = ChatGptMarketplaceName,
            ["interface"] = new JsonObject { ["displayName"] = "Kolinsky (local)" },
            ["plugins"] = new JsonArray
            {
                new JsonObject
                {
                    ["name"] = ServerKey,
                    ["source"] = new JsonObject { ["source"] = "local", ["path"] = "./plugins/kolinsky" },
                    ["policy"] = new JsonObject { ["installation"] = "AVAILABLE", ["authentication"] = "ON_INSTALL" },
                    ["category"] = "Productivity",
                },
            },
        });

        // Treat the path as a literal PowerShell argument, including spaces and apostrophes.
        // The command is copied for the user; never run it from Kolinsky.
        return "codex plugin marketplace add '" + root.Replace("'", "''", StringComparison.Ordinal) + "'";
    }

    private static void WriteJson(string path, JsonObject value)
    {
        // A failed or interrupted write must not leave partial JSON.
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, value.ToJsonString(Indented));
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
