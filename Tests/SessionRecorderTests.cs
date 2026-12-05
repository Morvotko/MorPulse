using Xunit;

namespace MorPulse.Tests;

public sealed class SessionRecorderTests : IDisposable
{
    private readonly string tempDir;

    public SessionRecorderTests()
    {
        tempDir = Path.Combine(Path.GetTempPath(), "MorPulseTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(tempDir))
            Directory.Delete(tempDir, recursive: true);
    }

    [Fact]
    public void Stop_ReturnsNull_WhenNotRecordingOrBelowAutoThresholds()
    {
        var recorder = new SessionRecorder();
        Assert.False(recorder.IsRecording);
        Assert.Equal(0, recorder.ElapsedSeconds);
        Assert.Null(recorder.Stop());

        // Too short (< 15s) for automatic session even with 30 samples
        recorder.Start("  ");
        Assert.Equal("Oyun", recorder.CurrentGameName);
        for (int i = 0; i < 30; i++)
            recorder.RecordSample(new FrameMetrics(60, 50, 45, 16.6, 0, []), 65f, 70f, 45f, 150f, i * 400L);
        Assert.Null(recorder.Stop());
        Assert.False(recorder.IsRecording);

        // Long enough (>= 15s) but fewer than 30 samples
        recorder.Start("TestGame");
        for (int i = 0; i < 10; i++)
            recorder.RecordSample(new FrameMetrics(60, 50, 45, 16.6, 0, []), 65f, 70f, 45f, 150f, i * 2000L);
        Assert.Null(recorder.Stop());
    }

    [Fact]
    public void Stop_ReturnsReport_WhenAutoThresholdMet_AndDownsamplesTimeline()
    {
        var recorder = new SessionRecorder();
        recorder.Start("Cyberpunk 2077");

        for (int i = 0; i < 150; i++)
        {
            var fps = new FrameMetrics(100 + (i % 10), 80, 70, 9.5, i % 50 == 0 ? 1 : 0, []);
            recorder.RecordSample(fps, 70f + (i % 5), 65f + (i % 4), 80f, 220f, i * 2000L);
        }

        GameSessionReport? report = recorder.Stop();
        Assert.NotNull(report);
        Assert.Equal("Cyberpunk 2077", report.GameName);
        Assert.Equal(298, report.DurationSeconds);
        Assert.InRange(report.AvgFps, 104.0, 105.0);
        Assert.Equal(3, report.StutterCount);
        Assert.Equal(74f, report.MaxCpuTemp);
        Assert.Equal(68f, report.MaxGpuTemp);
        Assert.Equal(80f, report.MaxCpuPower);
        Assert.Equal(220f, report.MaxGpuPower);
        Assert.Equal(120, report.Timeline.Count);
    }

    [Fact]
    public void ManualOrForceSave_UsesLowerThreshold()
    {
        var recorder = new SessionRecorder();
        recorder.Start("Indie", manual: true);
        recorder.RecordSample(null, 60f, null, null, null, 0);
        recorder.RecordSample(new FrameMetrics(120, 100, 90, 8.3, 0, []), 62f, 58f, 30f, 100f, 3000);

        GameSessionReport? report = recorder.Stop();
        Assert.NotNull(report);
        Assert.Equal(3, report.DurationSeconds);
        Assert.Equal(120, report.AvgFps);
        Assert.Equal(61f, report.AvgCpuTemp);
        Assert.Equal(58f, report.AvgGpuTemp);
    }

    [Fact]
    public void SessionStore_AddLoadDeleteAndToCsv_WorkCorrectly()
    {
        string path = Path.Combine(tempDir, "sessions.json");
        Assert.Empty(SessionStore.Load(path));

        File.WriteAllText(path, "{corrupt json");
        Assert.Empty(SessionStore.Load(path));

        for (int i = 0; i < 27; i++)
        {
            var r = new GameSessionReport(
                $"id-{i}", $"Game\n{i}", DateTime.UtcNow, 60, 100, 80, 70, 10, 1,
                75f, 70f, 68f, 64f, 65f, 180f,
                [new SessionTimelinePoint(0, 100, 70f, 64f)]);
            SessionStore.Add(r, path);
        }

        IReadOnlyList<GameSessionReport> loaded = SessionStore.Load(path);
        Assert.Equal(25, loaded.Count);
        Assert.Equal("id-26", loaded[0].Id);

        SessionStore.Delete("id-26", path);
        loaded = SessionStore.Load(path);
        Assert.Equal(24, loaded.Count);
        Assert.DoesNotContain(loaded, s => s.Id == "id-26");

        string csv = SessionStore.ToCsv(loaded[0]);
        Assert.Contains("# Oyun: Game 25", csv);
        Assert.Contains("Zaman,FPS,CPU_C,GPU_C", csv);
        Assert.Contains("0,100.0,70.0,64.0", csv);
    }
}
