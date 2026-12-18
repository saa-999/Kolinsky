using System.Buffers.Binary;
using System.Text.Json;

namespace Kolinsky.Core;

/// <summary>
/// Messages between Kolinsky.Mcp.exe and the app over a named pipe.
/// Each message is a 4-byte little-endian length followed by that many bytes of UTF-8 JSON.
/// </summary>
public static class McpPipe
{
    public const int MaxMessageBytes = 1024 * 1024;

    public const string Hello = "hello";
    public const string Generate = "generate";
    public const string Result = "result";
    public const string Error = "error";
    public const string Shutdown = "shutdown";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>One pipe per Windows user, so two accounts on one PC never meet.</summary>
    public static string PipeName(string userSid) => "Kolinsky.Mcp." + userSid;

    public static async Task WriteAsync(Stream stream, PipeMessage message, CancellationToken ct = default)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message, Json);
        if (body.Length > MaxMessageBytes)
            throw new InvalidDataException("Message is too large.");
        var frame = new byte[4 + body.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame, body.Length);
        body.CopyTo(frame, 4);
        await stream.WriteAsync(frame, ct);
        await stream.FlushAsync(ct);
    }

    /// <summary>
    /// Reads one message. Returns null when the other side closed the pipe cleanly.
    /// Throws <see cref="InvalidDataException"/> for a bad length or bad JSON.
    /// </summary>
    public static async Task<PipeMessage?> ReadAsync(Stream stream, CancellationToken ct = default)
    {
        var header = new byte[4];
        var got = await ReadFullyAsync(stream, header, ct);
        if (got == 0) return null;
        if (got < 4) throw new InvalidDataException("The pipe closed in the middle of a message.");

        var length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length <= 0 || length > MaxMessageBytes)
            throw new InvalidDataException($"Bad message length {length}.");

        var body = new byte[length];
        if (await ReadFullyAsync(stream, body, ct) < length)
            throw new InvalidDataException("The pipe closed in the middle of a message.");

        try
        {
            return JsonSerializer.Deserialize<PipeMessage>(body, Json)
                   ?? throw new InvalidDataException("Empty message.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Message is not valid JSON.", ex);
        }
    }

    private static async Task<int> ReadFullyAsync(Stream stream, byte[] buffer, CancellationToken ct)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var n = await stream.ReadAsync(buffer.AsMemory(total), ct);
            if (n == 0) break;
            total += n;
        }
        return total;
    }
}

public sealed class PipeMessage
{
    public string Type { get; set; } = "";
    public int Id { get; set; }

    /// <summary>Name of the MCP client, from its initialize request.</summary>
    public string? Client { get; set; }

    public ImageRequest? Request { get; set; }
    public ImageReply? Image { get; set; }
    public string? Error { get; set; }
}

/// <summary>What the app sends back after making an image.</summary>
public sealed class ImageReply
{
    public string HistoryId { get; set; } = "";
    public string FilePath { get; set; } = "";
    public long? Seed { get; set; }
    public string? RemoteUrl { get; set; }
}
