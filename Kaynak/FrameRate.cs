using System.Diagnostics;
using System.Globalization;

namespace MorPulse;

internal readonly record struct FrameMetrics(
    double Fps,
    double Low1PercentFps,
    double Low01PercentFps,
    double FrameTimeMs,
    int StutterCount,
    double[] RecentFrameTimesMs);

internal sealed class FrameRate
{
    private readonly object gate = new();
    private readonly Dictionary<ulong, FrameWindow> chains = new();
    private double[] durationBuffer = [];
    private int processId;

    public void SelectProcess(int id)
    {
        if (Volatile.Read(ref processId) == id)
            return;

        lock (gate)
        {
            Volatile.Write(ref processId, id);
            chains.Clear();
        }
    }

    public async Task ReadAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        int processColumn = -1;
        int chainColumn = -1;
        int durationColumn = -1;
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is string line)
        {
            if (line.StartsWith("Application,", StringComparison.Ordinal) ||
                line.StartsWith("\"Application\",", StringComparison.Ordinal))
            {
                processColumn = FindColumn(line, "ProcessID");
                chainColumn = FindColumn(line, "SwapChainAddress");
                durationColumn = FindColumn(line, "DisplayedTime");
                continue;
            }

            int target = Volatile.Read(ref processId);
            if (target != 0 && processColumn >= 0 && chainColumn >= 0 && durationColumn >= 0)
                AddFrame(line, target, processColumn, chainColumn, durationColumn);
        }
    }

    private void AddFrame(string line, int target, int processColumn, int chainColumn, int durationColumn)
    {
        if (!int.TryParse(Field(line, processColumn), NumberStyles.None, CultureInfo.InvariantCulture, out int id) ||
            id != target)
            return;

        ReadOnlySpan<char> chain = Field(line, chainColumn);
        if (!chain.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ||
            !ulong.TryParse(chain[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong address) ||
            !double.TryParse(Field(line, durationColumn), NumberStyles.Float, CultureInfo.InvariantCulture, out double duration) ||
            !double.IsFinite(duration) || duration <= 0)
            return;

        lock (gate)
        {
            if (id != processId)
                return;

            if (!chains.TryGetValue(address, out var frames))
                chains.Add(address, frames = new());

            long now = Stopwatch.GetTimestamp();
            frames.Add(now, duration);
        }
    }

    public double? Current() => CurrentMetrics()?.Fps;

    public FrameMetrics? CurrentMetrics()
    {
        lock (gate)
        {
            FrameWindow? primary = null;
            long now = Stopwatch.GetTimestamp();
            foreach (var frames in chains.Values)
            {
                frames.Prune(now);
                if (frames.Count > (primary?.Count ?? 1))
                    primary = frames;
            }

            if (primary is null || primary.Count <= 1 || primary.Total <= 0)
                return null;

            int count = primary.CopyDurations(ref durationBuffer, out double total);
            if (count <= 1 || total <= 0 || !double.IsFinite(total))
                return null;

            double avgFrameTimeMs = total / count;
            double fps = 1000.0 / avgFrameTimeMs;

            int recentCount = Math.Min(count, 60);
            double[] recentFrameTimesMs = new double[recentCount];
            Array.Copy(durationBuffer, count - recentCount, recentFrameTimesMs, 0, recentCount);

            double stutterThresholdMs = Math.Max(25.0, avgFrameTimeMs * 2.0);
            int stutterCount = 0;
            for (int i = 0; i < count; i++)
            {
                if (durationBuffer[i] > stutterThresholdMs)
                    stutterCount++;
            }

            Array.Sort(durationBuffer, 0, count);
            int slowestCount = Math.Clamp((int)Math.Ceiling(count * 0.01), 1, count);
            double worstSum = 0;
            for (int i = count - slowestCount; i < count; i++)
                worstSum += durationBuffer[i];

            double worstAvgMs = worstSum / slowestCount;
            double low1 = worstAvgMs > 0 ? Math.Min(fps, 1000.0 / worstAvgMs) : fps;

            int slowest01Count = Math.Clamp((int)Math.Ceiling(count * 0.001), 1, count);
            double worst01Sum = 0;
            for (int i = count - slowest01Count; i < count; i++)
                worst01Sum += durationBuffer[i];

            double worst01AvgMs = worst01Sum / slowest01Count;
            double low01 = worst01AvgMs > 0 ? Math.Min(low1, 1000.0 / worst01AvgMs) : low1;

            return new FrameMetrics(fps, low1, low01, avgFrameTimeMs, stutterCount, recentFrameTimesMs);
        }
    }

    private sealed class FrameWindow
    {
        private readonly Queue<(long Timestamp, double Milliseconds)> frames = new();
        public int Count => frames.Count;
        public double Total { get; private set; }

        public void Add(long time, double duration)
        {
            Prune(time);
            frames.Enqueue((time, duration));
            Total += duration;
        }

        public void Prune(long now)
        {
            long cutoff = now - Stopwatch.Frequency * 2;
            while (frames.TryPeek(out var frame) && frame.Timestamp < cutoff)
                Total -= frames.Dequeue().Milliseconds;
            if (frames.Count == 0)
                Total = 0;
            else if (Total <= 0)
                Total = RecalculateTotal();
        }

        public int CopyDurations(ref double[] buffer, out double total)
        {
            int count = frames.Count;
            if (buffer.Length < count)
                buffer = new double[Math.Max(count, buffer.Length == 0 ? 256 : buffer.Length * 2)];

            int index = 0;
            double sum = 0;
            foreach (var (_, milliseconds) in frames)
            {
                buffer[index++] = milliseconds;
                sum += milliseconds;
            }

            Total = sum;
            total = sum;
            return count;
        }

        private double RecalculateTotal()
        {
            double sum = 0;
            foreach (var (_, milliseconds) in frames)
                sum += milliseconds;
            return sum;
        }
    }

    private static int FindColumn(ReadOnlySpan<char> line, ReadOnlySpan<char> header)
    {
        int position = 0;
        for (int column = 0; TryReadField(line, ref position, unescape: true, out ReadOnlySpan<char> field); column++)
        {
            if (field.Equals(header, StringComparison.Ordinal))
                return column;
        }

        return -1;
    }

    private static ReadOnlySpan<char> Field(ReadOnlySpan<char> line, int column)
    {
        if (column < 0)
            return [];

        int position = 0;
        for (int current = 0; current < column; current++)
        {
            if (!TryReadField(line, ref position, unescape: false, out _))
                return [];
        }

        return TryReadField(line, ref position, unescape: true, out ReadOnlySpan<char> field) ? field : [];
    }

    private static bool TryReadField(ReadOnlySpan<char> line, scoped ref int position, bool unescape, out ReadOnlySpan<char> field)
    {
        if ((uint)position > (uint)line.Length)
        {
            field = [];
            return false;
        }

        ReadOnlySpan<char> remaining = line[position..];
        if (!remaining.IsEmpty && remaining[0] == '"')
        {
            int index = 1;
            bool hasEscapedQuote = false;
            while (index < remaining.Length)
            {
                int quote = remaining[index..].IndexOf('"');
                if (quote < 0)
                {
                    ReadOnlySpan<char> unclosed = remaining[1..];
                    position = line.Length + 1;
                    field = unescape && hasEscapedQuote ? UnescapeQuotes(unclosed) : unclosed;
                    return true;
                }

                index += quote;
                if (index + 1 < remaining.Length && remaining[index + 1] == '"')
                {
                    hasEscapedQuote = true;
                    index += 2;
                    continue;
                }

                ReadOnlySpan<char> quoted = remaining[1..index];
                int afterQuote = index + 1;
                if (afterQuote >= remaining.Length)
                {
                    position = line.Length + 1;
                }
                else if (remaining[afterQuote] == ',')
                {
                    position += afterQuote + 1;
                }
                else
                {
                    int nextComma = remaining[afterQuote..].IndexOf(',');
                    position = nextComma < 0 ? line.Length + 1 : position + afterQuote + nextComma + 1;
                }

                field = unescape && hasEscapedQuote ? UnescapeQuotes(quoted) : quoted;
                return true;
            }

            ReadOnlySpan<char> truncated = remaining[1..];
            position = line.Length + 1;
            field = unescape && hasEscapedQuote ? UnescapeQuotes(truncated) : truncated;
            return true;
        }

        int comma = remaining.IndexOf(',');
        if (comma < 0)
        {
            field = remaining;
            position = line.Length + 1;
        }
        else
        {
            field = remaining[..comma];
            position += comma + 1;
        }

        return true;
    }

    private static ReadOnlySpan<char> UnescapeQuotes(ReadOnlySpan<char> value) =>
        value.ToString().Replace("\"\"", "\"").AsSpan();
}
