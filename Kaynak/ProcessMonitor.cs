using System.ComponentModel;
using System.Diagnostics;

namespace MorPulse;

internal sealed record ProcessEntry(int Pid, string Name, double CpuPercent, double RamMb);

internal sealed record ProcessSnapshot(IReadOnlyList<ProcessEntry> TopCpu, IReadOnlyList<ProcessEntry> TopRam);

internal sealed class ProcessMonitor
{
    private const double BytesPerMiB = 1024.0 * 1024.0;
    private readonly object gate = new();
    private Dictionary<int, TimeSpan> previousCpuTimes = new();
    private long lastTimestamp;

    public ProcessSnapshot Sample()
    {
        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch
        {
            return new ProcessSnapshot([], []);
        }

        lock (gate)
        {
            long now = Stopwatch.GetTimestamp();
            double elapsedMs = lastTimestamp == 0
                ? 0
                : (now - lastTimestamp) * 1000.0 / Stopwatch.Frequency;
            int processorCount = Math.Max(1, Environment.ProcessorCount);

            var currentCpuTimes = new Dictionary<int, TimeSpan>(processes.Length);
            var entries = new List<ProcessEntry>(processes.Length);

            foreach (Process process in processes)
            {
                try
                {
                    int pid = process.Id;
                    if (pid <= 0)
                        continue;

                    string name = process.ProcessName;
                    long workingSet = process.WorkingSet64;
                    TimeSpan totalCpu = process.TotalProcessorTime;

                    currentCpuTimes[pid] = totalCpu;

                    double cpuPercent = 0;
                    if (elapsedMs > 0 &&
                        previousCpuTimes.TryGetValue(pid, out TimeSpan prevCpu) &&
                        totalCpu >= prevCpu)
                    {
                        double deltaMs = (totalCpu - prevCpu).TotalMilliseconds;
                        cpuPercent = Math.Clamp((deltaMs / (elapsedMs * processorCount)) * 100.0, 0.0, 100.0);
                    }

                    double ramMb = workingSet / BytesPerMiB;
                    entries.Add(new ProcessEntry(pid, name, cpuPercent, ramMb));
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException or UnauthorizedAccessException)
                {
                    // Sistem veya erişilemeyen süreçleri sessizce atla
                }
                finally
                {
                    process.Dispose();
                }
            }

            previousCpuTimes = currentCpuTimes;
            lastTimestamp = now;

            ProcessEntry[] topCpu = entries
                .OrderByDescending(e => e.CpuPercent)
                .ThenByDescending(e => e.RamMb)
                .Take(5)
                .ToArray();

            ProcessEntry[] topRam = entries
                .OrderByDescending(e => e.RamMb)
                .ThenByDescending(e => e.CpuPercent)
                .Take(5)
                .ToArray();

            return new ProcessSnapshot(topCpu, topRam);
        }
    }

    public void Reset()
    {
        lock (gate)
        {
            previousCpuTimes.Clear();
            lastTimestamp = 0;
        }
    }
}
