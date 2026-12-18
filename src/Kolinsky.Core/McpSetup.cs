using System.Text.Json;
using System.Text.Json.Nodes;

namespace Kolinsky.Core;

/// <summary>Config snippets that tell an MCP client how to start Kolinsky.Mcp.exe.</summary>
public static class McpSetup
{
    public const string ServerKey = "kolinsky";
    public const string ExeName = "Kolinsky.Mcp.exe";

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
}
