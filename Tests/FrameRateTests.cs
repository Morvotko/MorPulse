using System.Text;
using Xunit;

namespace MorPulse.Tests;

public sealed class FrameRateTests
{
    private const string Header = "Application,ProcessID,SwapChainAddress,DisplayedTime";

    [Fact]
    public async Task CurrentMetrics_ReturnsNull_WhenNoProcessSelectedOrSingleFrame()
    {
        var frameRate = new FrameRate();
        string csv = $"{Header}\n\"game.exe\",100,0x1000,16.0\n";
        await ReadCsvAsync(frameRate, csv);

        Assert.Null(frameRate.CurrentMetrics());

        frameRate.SelectProcess(100);
        await ReadCsvAsync(frameRate, csv);

        Assert.Null(frameRate.CurrentMetrics());
    }

    [Fact]
    public async Task CurrentMetrics_ComputesFpsLow1Low01AndStutters()
    {
        var frameRate = new FrameRate();
        frameRate.SelectProcess(4242);

        var sb = new StringBuilder();
        sb.AppendLine(Header);
        for (int i = 0; i < 999; i++)
            sb.AppendLine("\"my \"\"quoted\"\" game.exe\",4242,0xABCDEF,10.0");
        sb.AppendLine("\"my \"\"quoted\"\" game.exe\",4242,0xABCDEF,100.0");

        await ReadCsvAsync(frameRate, sb.ToString());

        FrameMetrics? metrics = frameRate.CurrentMetrics();
        Assert.NotNull(metrics);

        FrameMetrics m = metrics.Value;
        Assert.InRange(m.FrameTimeMs, 10.08, 10.10);
        Assert.InRange(m.Fps, 99.0, 99.2);
        Assert.True(m.Low01PercentFps <= m.Low1PercentFps);
        Assert.True(m.Low1PercentFps <= m.Fps);
        Assert.InRange(m.Low01PercentFps, 9.9, 10.1);
        Assert.Equal(1, m.StutterCount);
        Assert.Equal(60, m.RecentFrameTimesMs.Length);
    }

    [Fact]
    public async Task CurrentMetrics_FiltersOtherProcessesAndInvalidRows_AndPicksPrimaryChain()
    {
        var frameRate = new FrameRate();
        frameRate.SelectProcess(555);

        string csv = string.Join('\n',
            Header,
            "other.exe,999,0x1111,5.0",
            "game.exe,555,nothex,10.0",
            "game.exe,555,0x1111,0",
            "game.exe,555,0x1111,-4.0",
            "game.exe,555,0x2222,20.0",
            "game.exe,555,0x2222,20.0",
            "game.exe,555,0x1111,10.0",
            "game.exe,555,0x1111,10.0",
            "game.exe,555,0x1111,10.0");

        await ReadCsvAsync(frameRate, csv);

        FrameMetrics? metrics = frameRate.CurrentMetrics();
        Assert.NotNull(metrics);
        Assert.InRange(metrics.Value.Fps, 99.9, 100.1);
        Assert.Equal(3, metrics.Value.RecentFrameTimesMs.Length);
    }

    [Fact]
    public async Task SelectProcess_ClearsPreviousProcessData()
    {
        var frameRate = new FrameRate();
        frameRate.SelectProcess(10);
        await ReadCsvAsync(frameRate, $"{Header}\ngame.exe,10,0x1,10.0\ngame.exe,10,0x1,10.0\n");
        Assert.NotNull(frameRate.Current());

        frameRate.SelectProcess(10);
        Assert.NotNull(frameRate.Current());

        frameRate.SelectProcess(20);
        Assert.Null(frameRate.Current());
    }

    private static Task ReadCsvAsync(FrameRate frameRate, string csv)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return frameRate.ReadAsync(reader, CancellationToken.None);
    }
}
