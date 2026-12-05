using Xunit;

namespace MorPulse.Tests;

public sealed class ThermalAlertMonitorTests
{
    [Fact]
    public void Evaluate_RespectsSustainDurationAndResetOnDrop()
    {
        var monitor = new ThermalAlertMonitor();

        // Exceeds at t=0, sustain=5s -> no alert yet at t=0 or t=4000
        Assert.Empty(monitor.Evaluate(90f, 70f, 85, 80, 0, enabled: true, sustainSeconds: 5, cooldownSeconds: 120));
        Assert.Empty(monitor.Evaluate(91f, 70f, 85, 80, 4000, enabled: true, sustainSeconds: 5, cooldownSeconds: 120));

        // Drops below threshold at t=4500 -> resets sustain
        Assert.Empty(monitor.Evaluate(84f, 70f, 85, 80, 4500, enabled: true, sustainSeconds: 5, cooldownSeconds: 120));

        // Exceeds again at t=5000 -> should not fire at t=9000, fires at t=10000
        Assert.Empty(monitor.Evaluate(88f, 70f, 85, 80, 5000, enabled: true, sustainSeconds: 5, cooldownSeconds: 120));
        Assert.Empty(monitor.Evaluate(88f, 70f, 85, 80, 9000, enabled: true, sustainSeconds: 5, cooldownSeconds: 120));

        IReadOnlyList<ThermalAlert> alerts = monitor.Evaluate(89f, 70f, 85, 80, 10000, enabled: true, sustainSeconds: 5, cooldownSeconds: 120);
        ThermalAlert alert = Assert.Single(alerts);
        Assert.Equal("CPU", alert.Component);
        Assert.Equal(89f, alert.Temperature);
        Assert.Equal(85, alert.Threshold);
    }

    [Fact]
    public void Evaluate_RespectsCooldown_AndTracksCpuAndGpuIndependently()
    {
        var monitor = new ThermalAlertMonitor();

        // Both exceed at t=0
        Assert.Empty(monitor.Evaluate(90f, 85f, 85, 80, 0, enabled: true, sustainSeconds: 2, cooldownSeconds: 30));

        // Both fire at t=2000
        IReadOnlyList<ThermalAlert> first = monitor.Evaluate(90f, 85f, 85, 80, 2000, enabled: true, sustainSeconds: 2, cooldownSeconds: 30);
        Assert.Equal(2, first.Count);

        // Within cooldown at t=20000 -> no alerts
        Assert.Empty(monitor.Evaluate(92f, 86f, 85, 80, 20000, enabled: true, sustainSeconds: 2, cooldownSeconds: 30));

        // After cooldown at t=32000 -> fires again
        IReadOnlyList<ThermalAlert> second = monitor.Evaluate(92f, 86f, 85, 80, 32000, enabled: true, sustainSeconds: 2, cooldownSeconds: 30);
        Assert.Equal(2, second.Count);
    }

    [Fact]
    public void Evaluate_DisabledOrNonFinite_ResetsSustain_AndResetClearsCooldown()
    {
        var monitor = new ThermalAlertMonitor();

        Assert.Empty(monitor.Evaluate(90f, null, 85, 80, 0, enabled: true, sustainSeconds: 2, cooldownSeconds: 60));
        // Disabled resets sustain
        Assert.Empty(monitor.Evaluate(90f, null, 85, 80, 1500, enabled: false, sustainSeconds: 2, cooldownSeconds: 60));
        // Re-enabled at t=2000 starts sustain fresh
        Assert.Empty(monitor.Evaluate(90f, null, 85, 80, 2000, enabled: true, sustainSeconds: 2, cooldownSeconds: 60));
        Assert.Single(monitor.Evaluate(90f, float.NaN, 85, 80, 4000, enabled: true, sustainSeconds: 2, cooldownSeconds: 60));

        // Reset clears cooldown so immediate sustain=0 fires again
        monitor.Reset();
        Assert.Single(monitor.Evaluate(90f, null, 85, 80, 4500, enabled: true, sustainSeconds: 0, cooldownSeconds: 60));
    }
}
