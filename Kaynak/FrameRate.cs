using System.Diagnostics;
using System.Globalization;

namespace SicaklikGosterge;

internal sealed class FrameRate
{
    private readonly object gate = new();
    private readonly Dictionary<ulong, FrameWindow> chains = new();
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
            if (line.StartsWith("Application,", StringComparison.Ordinal))
            {
                string[] headers = line.Split(',');
                processColumn = Array.IndexOf(headers, "ProcessID");
                chainColumn = Array.IndexOf(headers, "SwapChainAddress");
                durationColumn = Array.IndexOf(headers, "DisplayedTime");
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

    public double? Current()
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

            return primary is null ? null : 1000 * primary.Count / primary.Total;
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
            long cutoff = now - Stopwatch.Frequency * 3 / 2;
            while (frames.TryPeek(out var frame) && frame.Timestamp < cutoff)
                Total -= frames.Dequeue().Milliseconds;
            if (frames.Count == 0)
                Total = 0;
        }
    }

    private static ReadOnlySpan<char> Field(ReadOnlySpan<char> line, int column)
    {
        for (int current = 0; current < column; current++)
        {
            int comma = line.IndexOf(',');
            if (comma < 0)
                return [];
            line = line[(comma + 1)..];
        }

        int end = line.IndexOf(',');
        return end < 0 ? line : line[..end];
    }
}
