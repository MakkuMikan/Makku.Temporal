namespace Makku.Temporal.Tests;

public class DurationTests
{
    [Fact]
    public void Parse_CalendarComponents_SetsCorrectFieldsAndSentinel()
    {
        var duration = Duration.Parse("P1Y1M", null);
        Assert.Equal(1, duration.Years);
        Assert.Equal(1, duration.Months);
        Assert.False(duration.HasPhysicalDuration);
    }

    [Fact]
    public void Arithmetic_PhysicalDuration_Succeeds()
    {
        var duration = Duration.Parse("PT1H", null);
        var start = new DateTime(2026, 1, 1);
        var result = start + duration;
        Assert.Equal(start.AddHours(1), result);
    }

    [Fact]
    public void Arithmetic_CalendarDuration_ThrowsException()
    {
        var duration = Duration.Parse("P1Y", null);
        var start = new DateTime(2026, 1, 1);
        Assert.Throws<InvalidOperationException>(() => start + duration);
    }

    [Fact]
    public void ToString_CalendarComponents_FormatsCorrectly()
    {
        var duration = new Duration(1, 1, 0, 0, 0, 0, 0);
        Assert.Equal("P1Y1M", duration.ToString());
    }

    [Fact]
    public void TryParse_HumanReadable_ParsesCorrectly()
    {
        Assert.True(Duration.TryParse("3h15m", null, out var duration));
        Assert.Equal(3, duration.Hours);
        Assert.Equal(15, duration.Minutes);

        Assert.True(Duration.TryParse("1d1h20m", null, out var duration2));
        Assert.Equal(1, duration2.Days);
        Assert.Equal(1, duration2.Hours);
        Assert.Equal(20, duration2.Minutes);
    }

    [Fact]
    public void ToString_CustomFormat_FormatsCorrectly()
    {
        var duration = new Duration(0, 0, 0, 0, 3, 15, 0);
        Assert.Equal("3:15:0", duration.ToString(DurationFormats.HoursMinutesSeconds, DurationFormatter.Instance));
    }
}