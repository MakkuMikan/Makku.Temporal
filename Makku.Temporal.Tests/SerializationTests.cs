using System.Text.Json;

namespace Makku.Temporal.Tests;

public class SerializationTests
{
    [Fact]
    public void Serialize_Duration_RoundTrip()
    {
        var options = new JsonSerializerOptions().AddTemporalConverters();
        var duration = new Duration(0, 0, 0, 1, 2, 30, 0);

        var json = JsonSerializer.Serialize(duration, options);
        var deserialized = JsonSerializer.Deserialize<Duration>(json, options);

        Assert.Equal(duration, deserialized);
    }

    [Fact]
    public void Serialize_Interval_RoundTrip()
    {
        var options = new JsonSerializerOptions().AddTemporalConverters();
        var interval = new Interval(DateTimeOffset.Parse("2023-01-01T00:00:00Z"), DateTimeOffset.Parse("2023-01-02T00:00:00Z"), null);

        var json = JsonSerializer.Serialize(interval, options);
        var deserialized = JsonSerializer.Deserialize<Interval>(json, options);

        Assert.Equal(interval, deserialized);
    }
}