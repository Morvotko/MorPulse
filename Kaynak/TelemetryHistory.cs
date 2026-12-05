namespace MorPulse;

internal sealed record TelemetryPoint(
    long TimestampMs,
    float? CpuTemp,
    float? CpuLoad,
    float? CpuPower,
    float? CpuClock,
    float? GpuTemp,
    float? GpuLoad,
    float? GpuPower,
    float? GpuClock,
    float? GpuVramUsed,
    float? RamLoad,
    float? RamStandbyGiB);

internal sealed class TelemetryHistory
{
    private readonly TelemetryPoint[] buffer;
    private readonly object sync = new();
    private int head;
    private int count;

    public TelemetryHistory(int capacity = 150)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        buffer = new TelemetryPoint[capacity];
    }

    public int Count
    {
        get
        {
            lock (sync)
                return count;
        }
    }

    public void Add(TelemetryPoint point)
    {
        lock (sync)
        {
            buffer[head] = point;
            head = (head + 1) % buffer.Length;
            if (count < buffer.Length)
                count++;
        }
    }

    public TelemetryPoint[] GetRecent(int maxPoints)
    {
        if (maxPoints <= 0)
            return [];

        lock (sync)
        {
            int take = Math.Min(maxPoints, count);
            if (take == 0)
                return [];

            var result = new TelemetryPoint[take];
            int start = (head - take + buffer.Length) % buffer.Length;
            for (int i = 0; i < take; i++)
                result[i] = buffer[(start + i) % buffer.Length];
            return result;
        }
    }

    public void Clear()
    {
        lock (sync)
        {
            Array.Clear(buffer);
            head = 0;
            count = 0;
        }
    }
}
