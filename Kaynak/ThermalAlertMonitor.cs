namespace MorPulse;

internal sealed record ThermalAlert(string Component, float Temperature, int Threshold);

internal sealed class ThermalAlertMonitor
{
    private readonly ComponentState cpuState = new();
    private readonly ComponentState gpuState = new();

    public IReadOnlyList<ThermalAlert> Evaluate(
        float? cpuTemp,
        float? gpuTemp,
        int cpuThreshold,
        int gpuThreshold,
        long nowMs,
        bool enabled,
        int sustainSeconds = 5,
        int cooldownSeconds = 120)
    {
        if (!enabled)
        {
            cpuState.ResetSustain();
            gpuState.ResetSustain();
            return [];
        }

        long sustainMs = Math.Max(0, sustainSeconds) * 1000L;
        long cooldownMs = Math.Max(0, cooldownSeconds) * 1000L;

        List<ThermalAlert>? alerts = null;
        CheckComponent("CPU", cpuTemp, cpuThreshold, nowMs, sustainMs, cooldownMs, cpuState, ref alerts);
        CheckComponent("GPU", gpuTemp, gpuThreshold, nowMs, sustainMs, cooldownMs, gpuState, ref alerts);

        return alerts is not null ? alerts : [];
    }

    public void Reset()
    {
        cpuState.ResetAll();
        gpuState.ResetAll();
    }

    private static void CheckComponent(
        string component,
        float? temperature,
        int threshold,
        long nowMs,
        long sustainMs,
        long cooldownMs,
        ComponentState state,
        ref List<ThermalAlert>? alerts)
    {
        if (temperature is not float temp || !float.IsFinite(temp) || temp < threshold)
        {
            state.ResetSustain();
            return;
        }

        state.ExceededSinceMs ??= nowMs;

        if (nowMs - state.ExceededSinceMs.Value < sustainMs)
            return;

        if (state.LastAlertMs.HasValue && nowMs - state.LastAlertMs.Value < cooldownMs)
            return;

        state.LastAlertMs = nowMs;
        alerts ??= [];
        alerts.Add(new ThermalAlert(component, temp, threshold));
    }

    private sealed class ComponentState
    {
        public long? ExceededSinceMs { get; set; }
        public long? LastAlertMs { get; set; }

        public void ResetSustain() => ExceededSinceMs = null;

        public void ResetAll()
        {
            ExceededSinceMs = null;
            LastAlertMs = null;
        }
    }
}
