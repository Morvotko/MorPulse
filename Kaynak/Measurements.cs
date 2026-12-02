using System.Globalization;

namespace MorPulse;

internal static class Metrics
{
    public const string CpuTemperature = "cpu-temperature";
    public const string CpuPower = "cpu-power";
    public const string GpuTemperature = "gpu-temperature";
    public const string GpuPower = "gpu-power";
    public const string RamLoad = "ram-load";
    public const string RamUsed = "ram-used";
    public const string Missing = "—";

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Format(float? value, string unit)
    {
        if (value is not float number)
            return Missing;

        string format = unit switch
        {
            "°C" => "0.##",
            "%" or "RPM" => "0",
            _ => "0.0"
        };
        return $"{number.ToString(format, Turkish)} {unit}";
    }

    public static bool IsHot(float? temperature, int threshold) =>
        temperature is float value && value >= threshold;
}

internal sealed record Sample(
    string Key, string ComponentKey, string Component, string Label, string Unit, float? Value, string? Source = null,
    float? Capacity = null);

internal sealed class Measurement(Sample sample)
{
    public Sample Sample { get; private set; } = sample;
    public float? Minimum { get; private set; }
    public float? Maximum { get; private set; }

    public void Update(Sample next)
    {
        if (IsValidReading(next, out float value))
        {
            if (Sample.Source is not null && !StringComparer.Ordinal.Equals(Sample.Source, next.Source))
                Reset();

            Minimum = Math.Min(Minimum ?? value, value);
            Maximum = Math.Max(Maximum ?? value, value);
            Sample = next;
        }
        else
        {
            Sample = next with { Value = null, Source = Sample.Source ?? next.Source };
        }
    }

    private static bool IsValidReading(Sample sample, out float value)
    {
        if (sample.Value is not float number || !float.IsFinite(number))
        {
            value = default;
            return false;
        }

        if (sample.Unit == "°C" && (number <= 0f || number > 200f))
        {
            value = default;
            return false;
        }

        value = number;
        return true;
    }

    public void MarkUnavailable() => Sample = Sample with { Value = null };

    public void Reset()
    {
        Minimum = null;
        Maximum = null;
    }
}

internal sealed class MeasurementSession
{
    private readonly Dictionary<string, Measurement> measurements = new();

    public IReadOnlyCollection<Measurement> Rows => measurements.Values;

    public Sample? Get(string key) =>
        measurements.TryGetValue(key, out Measurement? measurement) ? measurement.Sample : null;

    public void Accept(IEnumerable<Sample> samples, bool complete = true)
    {
        if (complete)
            foreach (Measurement measurement in measurements.Values)
                measurement.MarkUnavailable();

        foreach (Sample sample in samples)
        {
            if (!measurements.TryGetValue(sample.Key, out Measurement? measurement))
            {
                measurement = new Measurement(sample);
                measurements.Add(sample.Key, measurement);
            }

            measurement.Update(sample);
        }
    }

    public void MarkPrimaryUnavailable()
    {
        foreach (Measurement measurement in measurements.Values)
        {
            string key = measurement.Sample.Key;
            if (key.StartsWith("cpu-", StringComparison.Ordinal) || key.StartsWith("gpu-", StringComparison.Ordinal))
                measurement.MarkUnavailable();
        }
    }

    public void Reset()
    {
        foreach (Measurement measurement in measurements.Values)
            measurement.Reset();
    }
}
