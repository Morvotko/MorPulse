using Xunit;

namespace MorPulse.Tests;

public sealed class AppSettingsTests : IDisposable
{
    private readonly string tempDir;

    public AppSettingsTests()
    {
        tempDir = Path.Combine(Path.GetTempPath(), "MorPulseSettingsTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempDir))
            Directory.Delete(tempDir, recursive: true);
    }

    [Fact]
    public void Normalize_ClampsAndSanitizesAllFields()
    {
        var raw = new AppSettings
        {
            Language = "EN",
            CpuThreshold = 0,
            GpuThreshold = 999,
            ThermalSustainSeconds = 120,
            AutoRamCleanThresholdPercent = 10,
            AutoRamCleanMinStandbyGb = double.NaN,
            GameModeTargetPowerPlanGuid = "  8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c  ",
            OverlayHotkey = "   ",
            RecordHotkey = ""
        };

        AppSettings normalized = raw.Normalize();

        Assert.Equal("en", normalized.Language);
        Assert.Equal(ThresholdSettings.Minimum, normalized.CpuThreshold);
        Assert.Equal(ThresholdSettings.Maximum, normalized.GpuThreshold);
        Assert.Equal(60, normalized.ThermalSustainSeconds);
        Assert.Equal(50, normalized.AutoRamCleanThresholdPercent);
        Assert.Equal(AppSettings.Default.AutoRamCleanMinStandbyGb, normalized.AutoRamCleanMinStandbyGb);
        Assert.Equal("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", normalized.GameModeTargetPowerPlanGuid);
        Assert.Equal(AppSettings.Default.OverlayHotkey, normalized.OverlayHotkey);
        Assert.Equal(AppSettings.Default.RecordHotkey, normalized.RecordHotkey);

        ThresholdSettings thresholds = raw.ToThresholdSettings();
        Assert.Equal(ThresholdSettings.Minimum, thresholds.Cpu);
        Assert.Equal(ThresholdSettings.Maximum, thresholds.Gpu);
    }

    [Fact]
    public void Normalize_FallsBackToTurkishForUnknownLanguage()
    {
        AppSettings normalized = (AppSettings.Default with { Language = "de" }).Normalize();
        Assert.Equal("tr", normalized.Language);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsInTempDirectory_AndHandlesCorruptJson()
    {
        string path = Path.Combine(tempDir, "nested", "ayarlar.json");
        var settings = AppSettings.Default with
        {
            Language = "en",
            CpuThreshold = 92,
            GpuThreshold = 84,
            AutoRamCleanEnabled = true,
            AutoRamCleanMinStandbyGb = 4.5,
            GameModeAutoPowerPlan = true,
            OverlayHotkey = "Ctrl+Alt+O"
        };

        settings.Save(path);
        AppSettings loaded = AppSettings.Load(path);

        Assert.Equal("en", loaded.Language);
        Assert.Equal(92, loaded.CpuThreshold);
        Assert.Equal(84, loaded.GpuThreshold);
        Assert.True(loaded.AutoRamCleanEnabled);
        Assert.Equal(4.5, loaded.AutoRamCleanMinStandbyGb);
        Assert.True(loaded.GameModeAutoPowerPlan);
        Assert.Equal("Ctrl+Alt+O", loaded.OverlayHotkey);

        File.WriteAllText(path, "not valid json");
        Assert.Equal(AppSettings.Default, AppSettings.Load(path));
    }
}
