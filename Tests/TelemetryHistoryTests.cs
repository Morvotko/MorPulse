using Xunit;

namespace MorPulse.Tests;

public sealed class TelemetryHistoryTests
{
    private static TelemetryPoint Point(long ts, float cpuTemp = 50f) =>
        new(ts, cpuTemp, 20f, 35f, 4000f, 55f, 30f, 90f, 1800f, 4f, 45f, 2f);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ThrowsOnNonPositiveCapacity(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TelemetryHistory(capacity));
    }

    [Fact]
    public void EmptyHistory_ReturnsEmptyAndZeroCount()
    {
        var history = new TelemetryHistory(5);

        Assert.Equal(0, history.Count);
        Assert.Empty(history.GetRecent(10));
        Assert.Empty(history.GetRecent(0));
        Assert.Empty(history.GetRecent(-3));
    }

    [Fact]
    public void RingBufferOverflow_KeepsNewestInChronologicalOrder()
    {
        var history = new TelemetryHistory(3);
        for (int i = 1; i <= 5; i++)
            history.Add(Point(i * 1000L, 40f + i));

        Assert.Equal(3, history.Count);

        TelemetryPoint[] all = history.GetRecent(10);
        Assert.Equal([3000L, 4000L, 5000L], all.Select(p => p.TimestampMs).ToArray());

        TelemetryPoint[] lastTwo = history.GetRecent(2);
        Assert.Equal([4000L, 5000L], lastTwo.Select(p => p.TimestampMs).ToArray());
    }

    [Fact]
    public void Clear_ResetsCountAndItems()
    {
        var history = new TelemetryHistory(4);
        history.Add(Point(100));
        history.Add(Point(200));

        history.Clear();

        Assert.Equal(0, history.Count);
        Assert.Empty(history.GetRecent(4));
    }
}
