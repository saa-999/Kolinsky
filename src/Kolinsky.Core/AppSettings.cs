using System.Text.Json;

namespace Kolinsky.Core;

public enum BridgeMode
{
    /// <summary>A local page holds the image page in a hidden frame (the way the page's author describes).
    /// Some setups refuse to show perchance.org inside a frame, so this is no longer the default.</summary>
    Embedded,

    /// <summary>The image page is opened directly in the hidden browser. Default.</summary>
    Direct,
}

public sealed class AppSettings
{
    /// <summary>Bump when an old saved value must be replaced on load.</summary>
    public const int CurrentVersion = 2;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public int SettingsVersion { get; set; }

    public string Language { get; set; } = "ar";
    public BridgeMode Mode { get; set; } = BridgeMode.Direct;
    public int CooldownSeconds { get; set; } = 8;
    public int MaxPerHour { get; set; } = 40;
    public int TimeoutSeconds { get; set; } = 180;
    public GenerationOptions LastOptions { get; set; } = new();

    /// <summary>Look for a new version once a day when the app starts.</summary>
    public bool AutoCheckUpdates { get; set; } = true;
    public DateTimeOffset? LastUpdateCheck { get; set; }

    /// <summary>Let MCP clients such as Claude Desktop make images through the app. Off until the user turns it on.</summary>
    public bool McpEnabled { get; set; }

    public void Normalize()
    {
        if (SettingsVersion < 2)
        {
            // Version 1 saved the hidden-frame mode by default, which perchance.org can refuse.
            Mode = BridgeMode.Direct;
        }
        SettingsVersion = CurrentVersion;
        if (!Enum.IsDefined(Mode)) Mode = BridgeMode.Direct;
        if (Language != "ar" && Language != "en") Language = "ar";
        CooldownSeconds = Math.Clamp(CooldownSeconds, 3, 600);
        MaxPerHour = Math.Clamp(MaxPerHour, 1, 200);
        TimeoutSeconds = Math.Clamp(TimeoutSeconds, 30, 600);
        LastOptions ??= new GenerationOptions();
        if (!GenerationOptions.Resolutions.Contains(LastOptions.Resolution))
            LastOptions.Resolution = "512x768";
        LastOptions.GuidanceScale = Math.Clamp(LastOptions.GuidanceScale,
            GenerationOptions.MinGuidance, GenerationOptions.MaxGuidance);
    }

    public static AppSettings Load(string path)
    {
        AppSettings? s = null;
        try
        {
            if (File.Exists(path))
                s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions);
        }
        catch (JsonException) { }
        catch (IOException) { }
        s ??= new AppSettings();
        s.Normalize();
        return s;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
    }
}
