using System.Text.Json;

namespace MorPulse;

internal sealed record AppSettings
{
    public static readonly AppSettings Default = new();

    public string Language { get; init; } = "tr";
    public int CpuThreshold { get; init; } = 85;
    public int GpuThreshold { get; init; } = 80;
    public bool ThermalAlertsEnabled { get; init; } = true;
    public int ThermalSustainSeconds { get; init; } = 5;
    public bool AutoRamCleanEnabled { get; init; }
    public int AutoRamCleanThresholdPercent { get; init; } = 85;
    public double AutoRamCleanMinStandbyGb { get; init; } = 2.0;
    public bool GameModeAutoOverlay { get; init; }
    public bool GameModeAutoPowerPlan { get; init; }
    public string GameModeTargetPowerPlanGuid { get; init; } = string.Empty;
    public bool GameModeAutoRamClean { get; init; }
    public bool AutoRecordSessions { get; init; } = true;
    public string OverlayHotkey { get; init; } = "Ctrl+Shift+O";
    public string RecordHotkey { get; init; } = "Ctrl+Shift+R";

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MorPulse", "ayarlar.json");

    public static AppSettings Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path));
                if (settings is not null)
                    return settings.Normalize();
            }
            else
            {
                ThresholdSettings legacy = ThresholdSettings.Load(ThresholdSettings.FilePath);
                return (Default with
                {
                    CpuThreshold = legacy.Cpu,
                    GpuThreshold = legacy.Gpu
                }).Normalize();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Defaults cover a damaged or unreadable settings file.
        }

        return Default;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(Normalize()));
        File.Move(temporary, path, overwrite: true);
    }

    public AppSettings Normalize() => this with
    {
        Language = string.Equals(Language, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "tr",
        CpuThreshold = Math.Clamp(CpuThreshold, ThresholdSettings.Minimum, ThresholdSettings.Maximum),
        GpuThreshold = Math.Clamp(GpuThreshold, ThresholdSettings.Minimum, ThresholdSettings.Maximum),
        ThermalSustainSeconds = Math.Clamp(ThermalSustainSeconds, 1, 60),
        AutoRamCleanThresholdPercent = Math.Clamp(AutoRamCleanThresholdPercent, 50, 98),
        AutoRamCleanMinStandbyGb = double.IsFinite(AutoRamCleanMinStandbyGb)
            ? Math.Clamp(AutoRamCleanMinStandbyGb, 0.25, 64.0)
            : Default.AutoRamCleanMinStandbyGb,
        GameModeTargetPowerPlanGuid = (GameModeTargetPowerPlanGuid ?? string.Empty).Trim(),
        OverlayHotkey = string.IsNullOrWhiteSpace(OverlayHotkey) ? Default.OverlayHotkey : OverlayHotkey.Trim(),
        RecordHotkey = string.IsNullOrWhiteSpace(RecordHotkey) ? Default.RecordHotkey : RecordHotkey.Trim()
    };

    public ThresholdSettings ToThresholdSettings()
    {
        AppSettings normalized = Normalize();
        return new ThresholdSettings(normalized.CpuThreshold, normalized.GpuThreshold);
    }
}
