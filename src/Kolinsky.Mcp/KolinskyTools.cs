using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using Kolinsky.Core;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Kolinsky.Mcp;

/// <summary>The tools MCP clients see. Parameter names are snake_case on purpose: they are the JSON names.</summary>
[McpServerToolType]
public sealed class KolinskyTools(AppConnection app)
{
    /// <summary>
    /// Longer than a cold start can take (up to 45 seconds for the app's browser, then the app's own
    /// 180-second limit), so the app always answers first.
    /// </summary>
    private static readonly TimeSpan GenerateTimeout = TimeSpan.FromSeconds(300);

    private const string Disabled =
        "Kolinsky's MCP server is turned off. Open Kolinsky, click the gear button at the top right, " +
        "and turn on \"Let AI apps use Kolinsky\".";

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    [McpServerTool(Name = "generate_image", Title = "Generate image", ReadOnly = false, Destructive = false,
        Idempotent = false, OpenWorld = true)]
    [Description("Makes an image from a text description with Kolinsky and returns it. The image is also saved in " +
                 "Kolinsky's history. English descriptions work best. Kolinsky allows one image every 8 seconds and " +
                 "40 an hour; when the limit is reached the result says how long to wait. An image usually takes " +
                 "10 to 60 seconds.")]
    public async Task<CallToolResult> GenerateImage(
        McpServer server,
        [Description("What the image should show. Up to 1500 characters.")] string prompt,
        [Description("Things the image should avoid. Leave out to use Kolinsky's default list.")] string? negative_prompt = null,
        [Description("Style key from list_styles, for example \"anime\" or \"photo\". Leave out for no style.")] string? style = null,
        [Description("One of 512x512, 512x768 (portrait, the default), 768x512 (landscape), 768x768.")] string? size = null,
        [Description("How closely the image follows the prompt, from 1 to 30. Default 7.")] double? guidance = null,
        [Description("Seed to repeat an earlier image. Leave out for a random one.")] long? seed = null,
        [Description("Remove the background so the image is a cut-out with transparency.")] bool transparent_background = false,
        CancellationToken cancellationToken = default)
    {
        if (!IsEnabled()) return Error(Disabled);

        var request = new ImageRequest
        {
            Prompt = prompt,
            NegativePrompt = negative_prompt,
            Style = style,
            Size = size,
            Guidance = guidance,
            Seed = seed,
            TransparentBackground = transparent_background,
        };
        if (request.ToOptions(out var errors) == null) return Error(string.Join(" ", errors));

        var client = server.ClientInfo?.Title ?? server.ClientInfo?.Name ?? "an AI app";
        PipeMessage reply;
        try
        {
            reply = await app.SendAsync(new PipeMessage { Type = McpPipe.Generate, Request = request },
                client, GenerateTimeout, cancellationToken);
        }
        catch (KolinskyUnavailableException ex)
        {
            return Error(ex.Message);
        }

        if (reply.Type != McpPipe.Result || reply.Image == null)
            return Error(reply.Error ?? "Kolinsky couldn't make the image.");

        var info = $"Saved to {reply.Image.FilePath}" +
                   (reply.Image.Seed is { } s ? $"\nSeed: {s.ToString(CultureInfo.InvariantCulture)}" : "") +
                   (reply.Image.RemoteUrl is { Length: > 0 } url ? $"\nLink: {url}" : "") +
                   $"\nHistory id: {reply.Image.HistoryId}";
        return ImageResult(reply.Image.FilePath, info);
    }

    [McpServerTool(Name = "list_styles", Title = "List styles", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the style keys generate_image accepts, with their names.")]
    public static CallToolResult ListStyles()
    {
        if (!IsEnabled()) return Error(Disabled);
        var styles = StylePresets.All.Select(p => new { key = p.Key, name = p.NameEn });
        return Text(JsonSerializer.Serialize(styles));
    }

    [McpServerTool(Name = "list_history", Title = "List recent images", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the most recent images in Kolinsky's history, newest first. Use an id with get_image.")]
    public static CallToolResult ListHistory(
        [Description("How many images to list, from 1 to 100. Default 20.")] int limit = 20)
    {
        if (!IsEnabled()) return Error(Disabled);
        var items = HistoryStore.ReadOnlySnapshot(AppPaths.HistoryFolder)
            .Take(Math.Clamp(limit, 1, 100))
            .Select(i => new HistoryEntry(i.Id, i.CreatedAt, i.Prompt, i.Resolution, i.StyleKey, i.Seed));
        return Text(JsonSerializer.Serialize(items, Json));
    }

    [McpServerTool(Name = "get_image", Title = "Get image", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Returns one image from Kolinsky's history by its id from list_history or generate_image.")]
    public static CallToolResult GetImage([Description("The image's history id.")] string id)
    {
        if (!IsEnabled()) return Error(Disabled);
        var item = HistoryStore.ReadOnlySnapshot(AppPaths.HistoryFolder)
            .FirstOrDefault(i => string.Equals(i.Id, id?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (item == null) return Error($"No image with id \"{id}\" in Kolinsky's history. Use list_history to see the ids.");

        // The path comes from the history entry, never from the caller.
        var path = Path.Combine(AppPaths.HistoryFolder, Path.GetFileName(item.FileName));
        return ImageResult(path, $"Prompt: {item.Prompt}\nSize: {item.Resolution}\nSaved to {path}");
    }

    private sealed record HistoryEntry(string Id, DateTimeOffset Created, string Prompt, string Size, string Style, long? Seed);

    private static bool IsEnabled() => AppSettings.Load(AppPaths.SettingsFile).McpEnabled;

    private static CallToolResult ImageResult(string path, string info)
    {
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Error($"The image was made but couldn't be read from {path}: {ex.Message}");
        }

        return new CallToolResult
        {
            Content =
            [
                ImageContentBlock.FromBytes(bytes, MimeType(path)),
                new TextContentBlock { Text = info },
            ],
        };
    }

    private static string MimeType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        _ => "image/png",
    };

    private static CallToolResult Text(string text) => new() { Content = [new TextContentBlock { Text = text }] };

    private static CallToolResult Error(string text) =>
        new() { IsError = true, Content = [new TextContentBlock { Text = text }] };
}
