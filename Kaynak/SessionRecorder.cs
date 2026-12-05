using System.Globalization;
using System.Text;
using System.Text.Json;

namespace MorPulse;

internal sealed record SessionTimelinePoint(int ElapsedSec, double Fps, float? CpuTemp, float? GpuTemp);

internal sealed record GameSessionReport(
    string Id,
    string GameName,
    DateTime StartedAtUtc,
    int DurationSeconds,
    double AvgFps,
    double Low1PercentFps,
    double Low01PercentFps,
    double AvgFrameTimeMs,
    int StutterCount,
    float? MaxCpuTemp,
    float? AvgCpuTemp,
    float? MaxGpuTemp,
    float? AvgGpuTemp,
    float? MaxCpuPower,
    float? MaxGpuPower,
    IReadOnlyList<SessionTimelinePoint> Timeline);

internal sealed class SessionRecorder
{
    private const int MaxTimelinePoints = 120;
    private const long TimelineIntervalMs = 2000;

    private readonly List<SessionTimelinePoint> timeline = [];
    private bool isManual;
    private DateTime startedAtUtc;
    private long startTickMs;
    private long? firstSampleMs;
    private long lastSampleMs;
    private long lastTimelineMs;
    private bool usedExplicitNowMs;

    private int sampleCount;
    private int fpsSampleCount;
    private double fpsSum;
    private double low1Sum;
    private double low01Sum;
    private double frameTimeSum;
    private int stutterSum;

    private double cpuTempSum;
    private int cpuTempCount;
    private float? maxCpuTemp;

    private double gpuTempSum;
    private int gpuTempCount;
    private float? maxGpuTemp;

    private float? maxCpuPower;
    private float? maxGpuPower;

    public bool IsRecording { get; private set; }
    public string? CurrentGameName { get; private set; }

    public int ElapsedSeconds
    {
        get
        {
            if (!IsRecording)
                return 0;

            if (firstSampleMs.HasValue)
                return (int)Math.Max(0, (lastSampleMs - firstSampleMs.Value) / 1000);

            return (int)Math.Max(0, (Environment.TickCount64 - startTickMs) / 1000);
        }
    }

    public void Start(string gameName, bool manual = false)
    {
        ResetState();

        IsRecording = true;
        CurrentGameName = string.IsNullOrWhiteSpace(gameName) ? "Oyun" : gameName.Trim();
        isManual = manual;
        startedAtUtc = DateTime.UtcNow;
        startTickMs = Environment.TickCount64;
    }

    public void RecordSample(
        FrameMetrics? fps,
        float? cpuTemp,
        float? gpuTemp,
        float? cpuPower,
        float? gpuPower,
        long? nowMs = null)
    {
        if (!IsRecording)
            return;

        if (nowMs.HasValue)
            usedExplicitNowMs = true;

        long timestamp = nowMs ?? Environment.TickCount64;
        firstSampleMs ??= timestamp;
        lastSampleMs = timestamp;
        sampleCount++;

        if (fps is FrameMetrics metrics && double.IsFinite(metrics.Fps) && metrics.Fps > 0)
        {
            fpsSampleCount++;
            fpsSum += metrics.Fps;
            low1Sum += metrics.Low1PercentFps;
            low01Sum += metrics.Low01PercentFps;
            frameTimeSum += metrics.FrameTimeMs;
            stutterSum += Math.Max(0, metrics.StutterCount);
        }

        if (cpuTemp is float cpu && float.IsFinite(cpu))
        {
            cpuTempSum += cpu;
            cpuTempCount++;
            maxCpuTemp = maxCpuTemp.HasValue ? Math.Max(maxCpuTemp.Value, cpu) : cpu;
        }

        if (gpuTemp is float gpu && float.IsFinite(gpu))
        {
            gpuTempSum += gpu;
            gpuTempCount++;
            maxGpuTemp = maxGpuTemp.HasValue ? Math.Max(maxGpuTemp.Value, gpu) : gpu;
        }

        if (cpuPower is float cp && float.IsFinite(cp))
            maxCpuPower = maxCpuPower.HasValue ? Math.Max(maxCpuPower.Value, cp) : cp;

        if (gpuPower is float gp && float.IsFinite(gp))
            maxGpuPower = maxGpuPower.HasValue ? Math.Max(maxGpuPower.Value, gp) : gp;

        if (timeline.Count == 0 || timestamp - lastTimelineMs >= TimelineIntervalMs)
        {
            int elapsedSec = (int)Math.Max(0, (timestamp - firstSampleMs.Value) / 1000);
            double pointFps = fps is FrameMetrics f && double.IsFinite(f.Fps) ? f.Fps : 0;
            timeline.Add(new SessionTimelinePoint(elapsedSec, pointFps, cpuTemp, gpuTemp));
            lastTimelineMs = timestamp;
        }
    }

    public GameSessionReport? Stop(bool forceSave = false, long? nowMs = null)
    {
        if (!IsRecording)
            return null;

        long endMs = nowMs ?? (usedExplicitNowMs ? lastSampleMs : Environment.TickCount64);
        int durationSeconds = firstSampleMs.HasValue
            ? (int)Math.Max(0, (endMs - firstSampleMs.Value) / 1000)
            : 0;

        bool meetsThreshold = isManual || forceSave
            ? durationSeconds >= 3 && sampleCount >= 2
            : durationSeconds >= 15 && sampleCount >= 30;

        if (!meetsThreshold)
        {
            ResetState();
            return null;
        }

        GameSessionReport report = new(
            Id: Guid.NewGuid().ToString("N"),
            GameName: CurrentGameName ?? "Oyun",
            StartedAtUtc: startedAtUtc,
            DurationSeconds: durationSeconds,
            AvgFps: fpsSampleCount > 0 ? fpsSum / fpsSampleCount : 0,
            Low1PercentFps: fpsSampleCount > 0 ? low1Sum / fpsSampleCount : 0,
            Low01PercentFps: fpsSampleCount > 0 ? low01Sum / fpsSampleCount : 0,
            AvgFrameTimeMs: fpsSampleCount > 0 ? frameTimeSum / fpsSampleCount : 0,
            StutterCount: stutterSum,
            MaxCpuTemp: maxCpuTemp,
            AvgCpuTemp: cpuTempCount > 0 ? (float)(cpuTempSum / cpuTempCount) : null,
            MaxGpuTemp: maxGpuTemp,
            AvgGpuTemp: gpuTempCount > 0 ? (float)(gpuTempSum / gpuTempCount) : null,
            MaxCpuPower: maxCpuPower,
            MaxGpuPower: maxGpuPower,
            Timeline: DownsampleTimeline(timeline, MaxTimelinePoints));

        ResetState();
        return report;
    }

    private void ResetState()
    {
        IsRecording = false;
        CurrentGameName = null;
        isManual = false;
        startedAtUtc = default;
        startTickMs = 0;
        firstSampleMs = null;
        lastSampleMs = 0;
        lastTimelineMs = 0;
        usedExplicitNowMs = false;

        sampleCount = 0;
        fpsSampleCount = 0;
        fpsSum = 0;
        low1Sum = 0;
        low01Sum = 0;
        frameTimeSum = 0;
        stutterSum = 0;

        cpuTempSum = 0;
        cpuTempCount = 0;
        maxCpuTemp = null;

        gpuTempSum = 0;
        gpuTempCount = 0;
        maxGpuTemp = null;

        maxCpuPower = null;
        maxGpuPower = null;
        timeline.Clear();
    }

    private static IReadOnlyList<SessionTimelinePoint> DownsampleTimeline(
        List<SessionTimelinePoint> points,
        int maxPoints)
    {
        if (points.Count <= maxPoints)
            return points.ToArray();

        SessionTimelinePoint[] sampled = new SessionTimelinePoint[maxPoints];
        double step = (double)(points.Count - 1) / (maxPoints - 1);
        for (int i = 0; i < maxPoints; i++)
        {
            int index = (int)Math.Round(i * step);
            sampled[i] = points[Math.Clamp(index, 0, points.Count - 1)];
        }

        return sampled;
    }
}

internal static class SessionStore
{
    private const int MaxSessions = 25;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MorPulse", "oturumlar.json");

    public static IReadOnlyList<GameSessionReport> Load(string? path = null)
    {
        string targetPath = path ?? FilePath;
        try
        {
            if (!File.Exists(targetPath))
                return [];

            List<GameSessionReport>? sessions = JsonSerializer.Deserialize<List<GameSessionReport>>(
                File.ReadAllText(targetPath, Encoding.UTF8));
            return sessions is not null ? sessions : [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    public static void Save(IReadOnlyList<GameSessionReport> sessions, string? path = null)
    {
        string targetPath = path ?? FilePath;
        List<GameSessionReport> bounded = sessions.Take(MaxSessions).ToList();

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
        string temporary = targetPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(bounded, JsonOptions), Encoding.UTF8);
        File.Move(temporary, targetPath, overwrite: true);
    }

    public static void Add(GameSessionReport report, string? path = null)
    {
        List<GameSessionReport> sessions = Load(path).ToList();
        sessions.Insert(0, report);
        Save(sessions, path);
    }

    public static void Delete(string id, string? path = null)
    {
        List<GameSessionReport> sessions = Load(path)
            .Where(s => !string.Equals(s.Id, id, StringComparison.Ordinal))
            .ToList();
        Save(sessions, path);
    }

    public static string ToCsv(GameSessionReport report)
    {
        StringBuilder sb = new();
        string safeName = report.GameName.Replace('\r', ' ').Replace('\n', ' ');
        sb.AppendLine($"# Oyun: {safeName}");
        sb.AppendLine($"# Baslangic (UTC): {report.StartedAtUtc:O}");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"# Sure (sn): {report.DurationSeconds}"));
        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"# Ort FPS: {report.AvgFps:F1}, 1% Low: {report.Low1PercentFps:F1}, 0.1% Low: {report.Low01PercentFps:F1}, Stutter: {report.StutterCount}"));
        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"# Max CPU: {FormatTemp(report.MaxCpuTemp)} C, Max GPU: {FormatTemp(report.MaxGpuTemp)} C"));
        sb.AppendLine("Zaman,FPS,CPU_C,GPU_C");

        foreach (SessionTimelinePoint point in report.Timeline)
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{point.ElapsedSec},{point.Fps:F1},{FormatTemp(point.CpuTemp)},{FormatTemp(point.GpuTemp)}"));
        }

        return sb.ToString();
    }

    private static string FormatTemp(float? value) =>
        value.HasValue ? value.Value.ToString("F1", CultureInfo.InvariantCulture) : string.Empty;
}
