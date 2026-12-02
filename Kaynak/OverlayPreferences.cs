using System.Text.Json;
using System.Text.Json.Serialization;

namespace MorPulse;

internal enum OverlayCorner
{
    TopLeft = 0,
    TopRight = 1,
    BottomLeft = 2,
    BottomRight = 3
}

internal sealed record OverlayPreferences
{
    public const int MinimumSize = 60;
    public const int MaximumSize = 170;
    public const int MinimumOpacity = 25;
    public const int MaximumOpacity = 100;

    public bool ShowCpu { get; init; } = true;
    public bool ShowGpu { get; init; } = true;
    public bool ShowFps { get; init; } = true;
    public bool ShowLow1Percent { get; init; } = false;
    public bool ShowFrameTime { get; init; } = false;
    public bool TemperatureWarnings { get; init; } = true;
    public OverlayCorner Corner { get; init; } = OverlayCorner.TopLeft;
    public int SizePercent { get; init; } = 100;
    public int OpacityPercent { get; init; } = 93;
    public int TextRgb { get; init; } = 0xEDF3FB;
    public int BackgroundRgb { get; init; } = 0x101620;

    public static OverlayPreferences Default { get; } = new();
    public static string FilePath => Path.Combine(Path.GetDirectoryName(ThresholdSettings.FilePath)!, "oyun-gostergesi.json");

    [JsonIgnore] public bool NeedsFpsCapture => ShowFps || ShowLow1Percent || ShowFrameTime;
    [JsonIgnore] public int MetricCount =>
        (ShowCpu ? 1 : 0) + (ShowGpu ? 1 : 0) + (ShowFps ? 1 : 0) +
        (ShowLow1Percent ? 1 : 0) + (ShowFrameTime ? 1 : 0);
    [JsonIgnore] public Color TextColor => Color.FromArgb(unchecked((int)0xFF000000) | TextRgb);
    [JsonIgnore] public Color BackgroundColor => Color.FromArgb(unchecked((int)0xFF000000) | BackgroundRgb);

    public static OverlayPreferences Load(string path)
    {
        try
        {
            OverlayPreferences? settings = JsonSerializer.Deserialize<OverlayPreferences>(File.ReadAllText(path));
            return settings?.Normalize() ?? Default;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Default;
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(Normalize()));
        File.Move(temporary, path, overwrite: true);
    }

    private OverlayPreferences Normalize() => this with
    {
        SizePercent = Math.Clamp(SizePercent, MinimumSize, MaximumSize),
        OpacityPercent = Math.Clamp(OpacityPercent, MinimumOpacity, MaximumOpacity),
        TextRgb = TextRgb is >= 0 and <= 0xFFFFFF ? TextRgb : Default.TextRgb,
        BackgroundRgb = BackgroundRgb is >= 0 and <= 0xFFFFFF ? BackgroundRgb : Default.BackgroundRgb,
        Corner = Enum.IsDefined(Corner) ? Corner : OverlayCorner.TopLeft
    };
}
