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

internal enum OverlayLayout
{
    Horizontal = 0,
    Vertical = 1,
    Minimal = 2
}

internal sealed record OverlayPreferences
{
    public const int MinimumSize = 60;
    public const int MaximumSize = 170;
    public const int MinimumOpacity = 25;
    public const int MaximumOpacity = 100;
    public const int MinimumOffset = -300;
    public const int MaximumOffset = 300;

    public bool ShowCpu { get; init; } = true;
    public bool ShowCpuLoad { get; init; } = false;
    public bool ShowGpu { get; init; } = true;
    public bool ShowGpuLoad { get; init; } = false;
    public bool ShowVram { get; init; } = false;
    public bool ShowPower { get; init; } = false;
    public bool ShowFps { get; init; } = true;
    public bool ShowLow1Percent { get; init; } = false;
    public bool ShowLow01Percent { get; init; } = false;
    public bool ShowFrameTime { get; init; } = false;
    public bool ShowFrametimeGraph { get; init; } = false;
    public bool TemperatureWarnings { get; init; } = true;
    public OverlayCorner Corner { get; init; } = OverlayCorner.TopLeft;
    public OverlayLayout Layout { get; init; } = OverlayLayout.Horizontal;
    public int OffsetX { get; init; } = 0;
    public int OffsetY { get; init; } = 0;
    public int SizePercent { get; init; } = 100;
    public int OpacityPercent { get; init; } = 93;
    public int TextRgb { get; init; } = 0xEDF3FB;
    public int BackgroundRgb { get; init; } = 0x101620;

    public static OverlayPreferences Default { get; } = new();
    public static string FilePath => Path.Combine(Path.GetDirectoryName(ThresholdSettings.FilePath)!, "oyun-gostergesi.json");

    [JsonIgnore] public bool NeedsFpsCapture =>
        ShowFps || ShowLow1Percent || ShowLow01Percent || ShowFrameTime || ShowFrametimeGraph;

    [JsonIgnore] public int MetricCount =>
        (ShowCpu ? 1 : 0) + (ShowCpuLoad ? 1 : 0) +
        (ShowGpu ? 1 : 0) + (ShowGpuLoad ? 1 : 0) +
        (ShowVram ? 1 : 0) + (ShowPower ? 1 : 0) +
        (ShowFps ? 1 : 0) + (ShowLow1Percent ? 1 : 0) +
        (ShowLow01Percent ? 1 : 0) + (ShowFrameTime ? 1 : 0);

    [JsonIgnore] public bool HasContent => MetricCount > 0 || ShowFrametimeGraph;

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

    internal OverlayPreferences Normalize() => this with
    {
        SizePercent = Math.Clamp(SizePercent, MinimumSize, MaximumSize),
        OpacityPercent = Math.Clamp(OpacityPercent, MinimumOpacity, MaximumOpacity),
        OffsetX = Math.Clamp(OffsetX, MinimumOffset, MaximumOffset),
        OffsetY = Math.Clamp(OffsetY, MinimumOffset, MaximumOffset),
        TextRgb = TextRgb is >= 0 and <= 0xFFFFFF ? TextRgb : Default.TextRgb,
        BackgroundRgb = BackgroundRgb is >= 0 and <= 0xFFFFFF ? BackgroundRgb : Default.BackgroundRgb,
        Corner = Enum.IsDefined(Corner) ? Corner : OverlayCorner.TopLeft,
        Layout = Enum.IsDefined(Layout) ? Layout : OverlayLayout.Horizontal
    };
}
