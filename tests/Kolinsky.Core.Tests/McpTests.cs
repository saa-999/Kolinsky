using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Kolinsky.Core;

namespace Kolinsky.Core.Tests;

public sealed class ImageRequestTests
{
    [Fact]
    public void A_prompt_alone_gets_the_window_defaults()
    {
        var options = new ImageRequest { Prompt = "  a red fox in snow  " }.ToOptions(out var errors);

        Assert.Empty(errors);
        Assert.NotNull(options);
        Assert.Equal("a red fox in snow", options.Prompt);
        Assert.Equal(GenerationOptions.DefaultNegativePrompt, options.NegativePrompt);
        Assert.Equal(StylePresets.NoneKey, options.StyleKey);
        Assert.Equal("512x768", options.Resolution);
        Assert.Equal(GenerationOptions.DefaultGuidance, options.GuidanceScale);
        Assert.Null(options.Seed);
        Assert.False(options.RemoveBackground);
    }

    [Fact]
    public void Every_field_is_passed_through()
    {
        var options = new ImageRequest
        {
            Prompt = "a cat",
            NegativePrompt = "dogs",
            Style = "anime",
            Size = "768x512",
            Guidance = 12,
            Seed = 42,
            TransparentBackground = true,
        }.ToOptions(out _);

        Assert.NotNull(options);
        Assert.Equal("dogs", options.NegativePrompt);
        Assert.Equal("anime", options.StyleKey);
        Assert.Equal("768x512", options.Resolution);
        Assert.Equal(12, options.GuidanceScale);
        Assert.Equal(42, options.Seed);
        Assert.True(options.RemoveBackground);
    }

    [Fact]
    public void An_empty_negative_prompt_is_kept_empty()
    {
        var options = new ImageRequest { Prompt = "a cat", NegativePrompt = "" }.ToOptions(out _);
        Assert.Equal("", options!.NegativePrompt);
    }

    [Theory]
    [InlineData("Anime", "anime")]
    [InlineData("oil painting", "oil")]
    [InlineData(" 3D render ", "3d")]
    public void Styles_match_by_key_or_English_name_ignoring_case(string given, string key)
    {
        var options = new ImageRequest { Prompt = "a cat", Style = given }.ToOptions(out _);
        Assert.Equal(key, options!.StyleKey);
    }

    [Fact]
    public void Sizes_accept_the_multiplication_sign_and_capitals()
    {
        var options = new ImageRequest { Prompt = "a cat", Size = "768×768" }.ToOptions(out _);
        Assert.Equal("768x768", options!.Resolution);
        Assert.Equal("512x512", new ImageRequest { Prompt = "a cat", Size = "512X512" }.ToOptions(out _)!.Resolution);
    }

    [Fact]
    public void An_unknown_style_lists_the_valid_keys()
    {
        var options = new ImageRequest { Prompt = "a cat", Style = "vaporwave" }.ToOptions(out var errors);

        Assert.Null(options);
        var error = Assert.Single(errors);
        Assert.Contains("vaporwave", error);
        Assert.Contains("watercolor", error);
    }

    [Fact]
    public void Validation_errors_are_readable_English()
    {
        var options = new ImageRequest { Prompt = " ", Size = "1024x1024", Guidance = 50, Seed = -1 }.ToOptions(out var errors);

        Assert.Null(options);
        Assert.Equal(4, errors.Count);
        Assert.Contains(errors, e => e.Contains("prompt is empty"));
        Assert.Contains(errors, e => e.Contains("512x768"));
        Assert.Contains(errors, e => e.Contains("between 1 and 30"));
        Assert.Contains(errors, e => e.Contains("seed"));
        Assert.DoesNotContain(errors, e => e.Contains('_'));
    }

    [Fact]
    public void A_prompt_over_the_limit_is_refused()
    {
        var options = new ImageRequest { Prompt = new string('a', GenerationOptions.MaxPromptLength + 1) }.ToOptions(out var errors);
        Assert.Null(options);
        Assert.Contains("1500", Assert.Single(errors));
    }
}

public sealed class McpPipeTests
{
    [Fact]
    public async Task A_message_survives_a_round_trip()
    {
        using var stream = new MemoryStream();
        await McpPipe.WriteAsync(stream, new PipeMessage
        {
            Type = McpPipe.Generate,
            Id = 7,
            Client = "Claude",
            Request = new ImageRequest { Prompt = "a cat", Seed = 3, TransparentBackground = true },
        });
        await McpPipe.WriteAsync(stream, new PipeMessage
        {
            Type = McpPipe.Result,
            Id = 7,
            Image = new ImageReply { HistoryId = "abc", FilePath = @"C:\x\a.png", Seed = 3 },
        });
        stream.Position = 0;

        var first = await McpPipe.ReadAsync(stream);
        var second = await McpPipe.ReadAsync(stream);

        Assert.Equal(McpPipe.Generate, first!.Type);
        Assert.Equal(7, first.Id);
        Assert.Equal("a cat", first.Request!.Prompt);
        Assert.True(first.Request.TransparentBackground);
        Assert.Equal(@"C:\x\a.png", second!.Image!.FilePath);
        Assert.Null(await McpPipe.ReadAsync(stream)); // clean end
    }

    [Fact]
    public async Task Frames_are_a_little_endian_length_then_camel_case_json()
    {
        using var stream = new MemoryStream();
        await McpPipe.WriteAsync(stream, new PipeMessage { Type = McpPipe.Hello, Client = "VS Code" });

        var bytes = stream.ToArray();
        var length = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        Assert.Equal(bytes.Length - 4, length);
        var json = Encoding.UTF8.GetString(bytes, 4, length);
        Assert.Contains("\"type\":\"hello\"", json);
        Assert.Contains("\"client\":\"VS Code\"", json);
        Assert.DoesNotContain("request", json); // nulls are left out
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(McpPipe.MaxMessageBytes + 1)]
    public async Task A_bad_length_is_refused_before_reading_the_body(int length)
    {
        var header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, length);
        await Assert.ThrowsAsync<InvalidDataException>(() => McpPipe.ReadAsync(new MemoryStream(header)));
    }

    [Fact]
    public async Task A_message_cut_short_is_refused()
    {
        var frame = new byte[4 + 3];
        BinaryPrimitives.WriteInt32LittleEndian(frame, 10);
        await Assert.ThrowsAsync<InvalidDataException>(() => McpPipe.ReadAsync(new MemoryStream(frame)));
        await Assert.ThrowsAsync<InvalidDataException>(() => McpPipe.ReadAsync(new MemoryStream(new byte[] { 1, 0 })));
    }

    [Fact]
    public async Task A_body_that_is_not_json_is_refused()
    {
        var body = Encoding.UTF8.GetBytes("not json");
        var frame = new byte[4 + body.Length];
        BinaryPrimitives.WriteInt32LittleEndian(frame, body.Length);
        body.CopyTo(frame, 4);
        await Assert.ThrowsAsync<InvalidDataException>(() => McpPipe.ReadAsync(new MemoryStream(frame)));
    }

    [Fact]
    public async Task Writing_a_message_over_the_cap_fails()
    {
        var huge = new PipeMessage { Type = McpPipe.Error, Error = new string('x', McpPipe.MaxMessageBytes) };
        await Assert.ThrowsAsync<InvalidDataException>(() => McpPipe.WriteAsync(new MemoryStream(), huge));
    }

    [Fact]
    public void The_pipe_name_is_per_user()
    {
        Assert.Equal("Kolinsky.Mcp.S-1-5-21-1-2-3-1001", McpPipe.PipeName("S-1-5-21-1-2-3-1001"));
        Assert.NotEqual(McpPipe.PipeName("S-1-5-21-1"), McpPipe.PipeName("S-1-5-21-2"));
    }
}

public sealed class McpSetupTests
{
    private const string Exe = @"C:\Users\me\My Apps\Kolinsky\Kolinsky.Mcp.exe";

    [Fact]
    public void Claude_Desktop_config_points_at_the_exe()
    {
        using var doc = JsonDocument.Parse(McpSetup.ClaudeDesktop(Exe));
        var server = doc.RootElement.GetProperty("mcpServers").GetProperty("kolinsky");
        Assert.Equal(Exe, server.GetProperty("command").GetString());
    }

    [Fact]
    public void VS_Code_config_uses_stdio()
    {
        using var doc = JsonDocument.Parse(McpSetup.VsCode(Exe));
        var server = doc.RootElement.GetProperty("servers").GetProperty("kolinsky");
        Assert.Equal("stdio", server.GetProperty("type").GetString());
        Assert.Equal(Exe, server.GetProperty("command").GetString());
    }

    [Fact]
    public void Backslashes_are_escaped_so_the_json_can_be_pasted_as_is()
    {
        Assert.Contains(@"C:\\Users\\me\\My Apps", McpSetup.ClaudeDesktop(Exe));
    }
}

public sealed class ChatGptSetupTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kolinsky test's " + Guid.NewGuid().ToString("N"));
    private string Marketplace => Path.Combine(_dir, "chatgpt-marketplace");
    private string Exe => Path.Combine(_dir, "My Apps", McpSetup.ExeName);
    private string Plugin => Path.Combine(Marketplace, "plugins", "kolinsky");
    private static TimeSpan Wait => new AppSettings().McpWaitTime;

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    private void CreateExecutable()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Exe)!);
        File.WriteAllText(Exe, "test fixture");
    }

    [Fact]
    public void Creates_a_local_desktop_plugin_with_a_stdio_server()
    {
        CreateExecutable();
        var command = McpSetup.PrepareChatGptMarketplace(Marketplace, Exe, Wait);

        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(Plugin, ".codex-plugin", "plugin.json")));
        Assert.Equal("kolinsky", manifest.RootElement.GetProperty("name").GetString());
        Assert.Equal("./.mcp.json", manifest.RootElement.GetProperty("mcpServers").GetString());

        using var mcp = JsonDocument.Parse(File.ReadAllText(Path.Combine(Plugin, ".mcp.json")));
        var server = mcp.RootElement.GetProperty("mcpServers").GetProperty("kolinsky");
        Assert.Equal(Exe, server.GetProperty("command").GetString());
        Assert.Equal(Path.GetDirectoryName(Exe), server.GetProperty("cwd").GetString());
        Assert.False(server.TryGetProperty("url", out _));
        Assert.False(server.TryGetProperty("env", out _));

        using var catalog = JsonDocument.Parse(File.ReadAllText(Path.Combine(Marketplace, ".agents", "plugins", "marketplace.json")));
        Assert.Equal(McpSetup.ChatGptMarketplaceName, catalog.RootElement.GetProperty("name").GetString());
        var entry = catalog.RootElement.GetProperty("plugins").EnumerateArray().Single();
        Assert.Equal("kolinsky", entry.GetProperty("name").GetString());
        var source = entry.GetProperty("source");
        Assert.Equal("local", source.GetProperty("source").GetString());
        Assert.Equal(Plugin, Path.GetFullPath(Path.Combine(Marketplace, source.GetProperty("path").GetString()!)));
        Assert.Equal("codex plugin marketplace add '" + Marketplace.Replace("'", "''", StringComparison.Ordinal) + "'", command);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(180)]
    [InlineData(600)]
    public void ChatGpt_waits_longer_than_Kolinsky_does(int timeoutSeconds)
    {
        CreateExecutable();
        var wait = new AppSettings { TimeoutSeconds = timeoutSeconds }.McpWaitTime;
        McpSetup.PrepareChatGptMarketplace(Marketplace, Exe, wait);

        using var mcp = JsonDocument.Parse(File.ReadAllText(Path.Combine(Plugin, ".mcp.json")));
        var seconds = mcp.RootElement.GetProperty("mcpServers").GetProperty("kolinsky").GetProperty("tool_timeout_sec").GetInt32();
        Assert.True(seconds > wait.TotalSeconds, $"{seconds} is not longer than {wait.TotalSeconds}");
    }

    [Fact]
    public void Preparing_again_removes_the_portable_files_older_versions_wrote()
    {
        CreateExecutable();
        Directory.CreateDirectory(Plugin);
        File.WriteAllText(Path.Combine(Plugin, "plugin.json"), "{}");
        File.WriteAllText(Path.Combine(Plugin, "mcp.json"), "{}");

        McpSetup.PrepareChatGptMarketplace(Marketplace, Exe, Wait);

        Assert.False(File.Exists(Path.Combine(Plugin, "plugin.json")));
        Assert.False(File.Exists(Path.Combine(Plugin, "mcp.json")));
        Assert.True(File.Exists(Path.Combine(Plugin, ".codex-plugin", "plugin.json")));
    }

    [Fact]
    public void Preparing_again_updates_the_path_and_keeps_other_files()
    {
        CreateExecutable();
        McpSetup.PrepareChatGptMarketplace(Marketplace, Exe, Wait);
        var untouched = Path.Combine(Marketplace, "keep.txt");
        File.WriteAllText(untouched, "keep");
        var otherExe = Path.Combine(_dir, McpSetup.ExeName);
        File.WriteAllText(otherExe, "test fixture");
        McpSetup.PrepareChatGptMarketplace(Marketplace, otherExe, Wait);

        using var mcp = JsonDocument.Parse(File.ReadAllText(Path.Combine(Plugin, ".mcp.json")));
        Assert.Equal(otherExe, mcp.RootElement.GetProperty("mcpServers").GetProperty("kolinsky").GetProperty("command").GetString());
        Assert.Equal("keep", File.ReadAllText(untouched));
        Assert.Empty(Directory.GetFiles(Marketplace, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public void Missing_mcp_executable_does_not_create_a_marketplace()
    {
        Assert.Throws<FileNotFoundException>(() => McpSetup.PrepareChatGptMarketplace(Marketplace, Exe, Wait));
        Assert.False(Directory.Exists(Marketplace));
    }
}

public sealed class HistorySnapshotTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kolinsky-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void A_missing_folder_gives_an_empty_list()
    {
        Assert.Empty(HistoryStore.ReadOnlySnapshot(_dir));
    }

    [Fact]
    public void It_sees_what_the_app_saved_newest_first()
    {
        var store = new HistoryStore(_dir);
        var ok = new GenerationResult("id", true, null, null, 1, null);
        store.Add(new GenerationOptions { Prompt = "first" }, ok, new byte[] { 1 }, ".png");
        Thread.Sleep(5);
        store.Add(new GenerationOptions { Prompt = "second" }, ok, new byte[] { 2 }, ".png");

        Assert.Equal(new[] { "second", "first" }, HistoryStore.ReadOnlySnapshot(_dir).Select(i => i.Prompt));
    }

    [Fact]
    public void A_broken_index_gives_an_empty_list_and_changes_nothing()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "index.json"), "{ half written");

        Assert.Empty(HistoryStore.ReadOnlySnapshot(_dir));
        Assert.Single(Directory.GetFiles(_dir)); // no .broken copy
    }
}
