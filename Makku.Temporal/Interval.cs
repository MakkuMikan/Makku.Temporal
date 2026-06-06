using System;
using System.Globalization;

namespace Makku.Temporal;

/// <summary>
///     Represents a time interval defined by start/end times or a duration.
/// </summary>
#if NETSTANDARD2_0
public readonly struct Interval : IEquatable<Interval>, IFormattable
#else
public readonly struct Interval : IEquatable<Interval>, IFormattable, ISpanFormattable
#endif
{
    /// <summary>
    ///     Specifies the type of definition used for the interval.
    /// </summary>
    public enum IntervalType
    {
        /// <summary> Defined by start and end times. </summary>
        StartEnd,

        /// <summary> Defined by start time and a duration. </summary>
        StartDuration,

        /// <summary> Defined by duration and end time. </summary>
        DurationEnd,

        /// <summary> Defined by duration only. </summary>
        DurationOnly
    }
    // ...

    private readonly DateTimeOffset? _start;
    private readonly DateTimeOffset? _end;
    private readonly Duration? _duration;
    public readonly IntervalType Type;

    public Interval(DateTimeOffset? start, DateTimeOffset? end, Duration? duration)
    {
        Type = (start.HasValue, end.HasValue, duration.HasValue) switch
        {
            (true, true, false) => IntervalType.StartEnd,
            (true, false, true) => IntervalType.StartDuration,
            (false, true, true) => IntervalType.DurationEnd,
            (false, false, true) => IntervalType.DurationOnly,
            (true, false, false) => throw new ArgumentException("End or Duration is required"),
            (false, true, false) => throw new ArgumentException("Start or Duration is required"),
            (true, true, true) => IntervalType.StartEnd,
            (false, false, false) => throw new ArgumentException("All parameters are null")
        };

        _duration = duration;
        if (Type is IntervalType.DurationOnly)
        {
            _start = null;
            _end = null;
        }
        else
        {
            _start = start ?? end!.Value - TimeSpan.FromTicks(duration!.Value.Ticks);
            _end = end ?? start!.Value + TimeSpan.FromTicks(duration!.Value.Ticks);
        }
    }

    public DateTimeOffset Start => _start ?? throw new InvalidOperationException("Start is not defined.");
    public DateTimeOffset End => _end ?? throw new InvalidOperationException("End is not defined.");
    public Duration Duration => _duration ?? throw new InvalidOperationException("Duration is not defined.");

    /// <summary>
    ///     Checks if the interval contains the specified time point.
    /// </summary>
    public bool Contains(DateTimeOffset time) => time >= Start && time <= End;

    /// <summary>
    ///     Returns the duration of the interval.
    /// </summary>
    public Duration GetDuration() => _duration ?? new Duration(0, 0, 0, 0, 0, 0, (End - Start).Ticks);

    /// <summary>
    ///     Shifts the interval by the specified duration.
    /// </summary>
    public Interval Add(Duration duration)
    {
        var newStart = Start.Add(TimeSpan.FromTicks(duration.Ticks));
        var newEnd = End.Add(TimeSpan.FromTicks(duration.Ticks));
        return new Interval(newStart, newEnd, _duration);
    }

    public bool Equals(Interval other)
        => Type == other.Type && _start == other._start && _end == other._end && _duration == other._duration;

    public override bool Equals(object? obj) => obj is Interval other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = hash * 31 + Type.GetHashCode();
            hash = hash * 31 + _start.GetHashCode();
            hash = hash * 31 + _end.GetHashCode();
            hash = hash * 31 + _duration.GetHashCode();
            return hash;
        }
    }

    public override string ToString() => ToString("G", CultureInfo.CurrentCulture);

    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        format ??= TemporalFormats.Iso;

        return format switch
        {
            TemporalFormats.Iso => Type switch
            {
                IntervalType.StartEnd => $"{_start:O}/{_end:O}",
                IntervalType.StartDuration => $"{_start:O}/{_duration}",
                IntervalType.DurationEnd => $"{_duration}/{_end:O}",
                IntervalType.DurationOnly => $"{_duration}",
                _ => throw new InvalidOperationException()
            },
            TemporalFormats.HumanCompact => $"{_start:g} – {_end:g}",
            TemporalFormats.HumanDetailed => $"From {_start:F} to {_end:F}",
            _ => throw new FormatException($"Format '{format}' is not supported.")
        };
    }

#if !NETSTANDARD2_0
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        // Simple implementation for demo
        var formatted = ToString(format.ToString(), provider);
        if (formatted.Length > destination.Length)
        {
            charsWritten = 0;
            return false;
        }

        formatted.AsSpan().CopyTo(destination);
        charsWritten = formatted.Length;
        return true;
    }
#endif


    public static Interval ParseExact(string s, string format, IFormatProvider? provider)
    {
        if (TryParseExact(s, format, provider, out var result)) return result;
        throw new FormatException($"Input string was not in the correct format for the specified format '{format}'.");
    }

    public static bool TryParseExact(string s, string format, IFormatProvider? provider, out Interval result)
        => TryParseExactSpan(s.AsSpan(), format, provider, out result);

    private static bool TryParseExactSpan(ReadOnlySpan<char> s, string format, IFormatProvider? provider, out Interval result)
        =>
            // For Interval, simple parsing works
            TryParse(s, provider, out result);

    public static Interval Parse(string s) => Parse(s, null);
    public static Interval Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static Interval Parse(ReadOnlySpan<char> s) => Parse(s, null);
    public static Interval Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out var result)) return result;
        throw new FormatException("Invalid interval format.");
    }

    public static bool TryParse(string? s, out Interval result) => TryParse(s, null, out result);
    public static bool TryParse(string? s, IFormatProvider? provider, out Interval result) => TryParse(s.AsSpan(), provider, out result);

    public static bool TryParse(ReadOnlySpan<char> s, out Interval result) => TryParse(s, null, out result);
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Interval result)
    {
        result = default;

        // Manually find the split char '/'
        var splitIndex = s.IndexOf('/');
        if (splitIndex == -1)
        {
            if (Duration.TryParse(s, provider, out var duration))
            {
                result = new Interval(null, null, duration);
                return true;
            }

            return false;
        }

        var left = s.Slice(0, splitIndex);
        var right = s.Slice(splitIndex + 1);

        if (DateTimeOffset.TryParse(left.ToString(), provider, DateTimeStyles.None, out var start))
        {
            if (DateTimeOffset.TryParse(right.ToString(), provider, DateTimeStyles.None, out var end))
            {
                result = new Interval(start, end, null);
                return true;
            }

            if (Duration.TryParse(right, provider, out var duration))
            {
                result = new Interval(start, null, duration);
                return true;
            }
        }
        else if (Duration.TryParse(left, provider, out var d1))
        {
            if (DateTimeOffset.TryParse(right.ToString(), provider, DateTimeStyles.None, out var end))
            {
                result = new Interval(null, end, d1);
                return true;
            }
        }

        return false;
    }
}