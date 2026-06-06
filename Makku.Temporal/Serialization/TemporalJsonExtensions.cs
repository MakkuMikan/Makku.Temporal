#if !NETSTANDARD2_0
using System.Text.Json;
using Makku.Temporal.Serialization;

namespace Makku.Temporal;

/// <summary>
///     Provides extension methods for JSON serialization.
/// </summary>
public static class TemporalJsonExtensions
{
    /// <summary>
    ///     Configures <see cref="JsonSerializerOptions" /> with converters for temporal types.
    /// </summary>
    public static JsonSerializerOptions AddTemporalConverters(this JsonSerializerOptions options)
    {
        options.Converters.Add(new DurationJsonConverter());
        options.Converters.Add(new IntervalJsonConverter());
        return options;
    }
}
#endif