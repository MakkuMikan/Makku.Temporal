#if !NETSTANDARD2_0
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Makku.Temporal.Serialization;

/// <summary>
///     JSON converter for <see cref="Duration" />.
/// </summary>
public class DurationJsonConverter : JsonConverter<Duration>
{
    public override Duration Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var s = reader.GetString();
        return s == null ? default : Duration.Parse(s, null);
    }

    public override void Write(Utf8JsonWriter writer, Duration value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
#endif