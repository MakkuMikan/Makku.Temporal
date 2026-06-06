#if !NETSTANDARD2_0
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Makku.Temporal.Serialization;

/// <summary>
///     JSON converter for <see cref="Interval" />.
/// </summary>
public class IntervalJsonConverter : JsonConverter<Interval>
{
    public override Interval Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var s = reader.GetString();
        return s == null ? default : Interval.Parse(s, null);
    }

    public override void Write(Utf8JsonWriter writer, Interval value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
#endif