using System;
using System.Text;
using Makku.Temporal.Internal;

namespace Makku.Temporal;

/// <summary>
///     Represents a duration of time, supporting ISO 8601 parsing and calendar-aware arithmetic.
/// </summary>
#if NETSTANDARD2_0
public readonly struct Duration : IEquatable<Duration>, IComparable<Duration>, IComparable, IFormattable
#else
public readonly struct Duration : IEquatable<Duration>, IComparable<Duration>, IComparable, IFormattable, ISpanFormattable
#endif
{
    private const long TicksPerSecond = 10_000_000;
    private const long TicksPerMinute = TicksPerSecond * 60;
    private const long TicksPerHour = TicksPerMinute * 60;
    private const long TicksPerDay = TicksPerHour * 24;

    /// <summary>
    ///     Gets the number of years in the duration.
    /// </summary>
    public int Years { get; init; }

    /// <summary>
    ///     Gets the number of months in the duration.
    /// </summary>
    public int Months { get; init; }

    /// <summary>
    ///     Gets the number of weeks in the duration.
    /// </summary>
    public int Weeks { get; init; }

    /// <summary>
    ///     Gets the number of days in the duration.
    /// </summary>
    public int Days { get; init; }

    /// <summary>
    ///     Gets the number of hours in the duration.
    /// </summary>
    public int Hours { get; init; }

    /// <summary>
    ///     Gets the number of minutes in the duration.
    /// </summary>
    public int Minutes { get; init; }

    /// <summary>
    ///     Gets the number of seconds in the duration.
    /// </summary>
    public long Seconds { get; init; }

    /// <summary>
    ///     Gets a value indicating whether this duration represents a fixed physical duration (as opposed to a calendar-based
    ///     one).
    /// </summary>
    public bool HasPhysicalDuration { get; init; }

    public Duration(long ticks)
    {
        Ticks = ticks;
        HasPhysicalDuration = true;
        Years = 0;
        Months = 0;
        Weeks = 0;
        // Note: Simplistic conversion back to fields, may not represent raw input
        var absTicks = Math.Abs(ticks);
        Days = (int)(absTicks / TicksPerDay);
        Hours = (int)(absTicks % TicksPerDay / TicksPerHour);
        Minutes = (int)(absTicks % TicksPerHour / TicksPerMinute);
        Seconds = absTicks % TicksPerMinute / TicksPerSecond;
    }

    public Duration(int years, int months, int weeks, int days, int hours, int minutes, long seconds)
    {
        Years = years;
        Months = months;
        Weeks = weeks;
        Days = days;
        Hours = hours;
        Minutes = minutes;
        Seconds = seconds;
        HasPhysicalDuration = years == 0 && months == 0 && weeks == 0;

        // Calculate approximate ticks for physical arithmetic if safe
        Ticks = HasPhysicalDuration ? days * TicksPerDay + hours * TicksPerHour + minutes * TicksPerMinute + seconds * TicksPerSecond : 0;
    }

    public long Ticks { get; }

    public bool Negative => Ticks < 0;

    public static bool operator ==(Duration left, Duration right) => left.Ticks == right.Ticks;
    public static bool operator !=(Duration left, Duration right) => left.Ticks != right.Ticks;

    public static DateTime operator +(DateTime dateTime, Duration duration)
    {
        if (!duration.HasPhysicalDuration) throw new InvalidOperationException("Use Apply(DateTime) for calendar-aware durations.");
        return dateTime.AddTicks(duration.Ticks);
    }

    public static DateTime operator -(DateTime dateTime, Duration duration)
    {
        if (!duration.HasPhysicalDuration) throw new InvalidOperationException("Use Apply(DateTime) for calendar-aware durations.");
        return dateTime.AddTicks(-duration.Ticks);
    }

    public override bool Equals(object? obj) => obj is Duration other && Equals(other);
    public bool Equals(Duration other) => Ticks == other.Ticks;
    public override int GetHashCode() => Ticks.GetHashCode();

    public int CompareTo(object? obj) => obj is Duration other ? CompareTo(other) : throw new ArgumentException();
    public int CompareTo(Duration other) => Ticks.CompareTo(other.Ticks);

    /// <summary>
    ///     Returns the string representation of the duration using <see cref="DurationFormats.ISO" />.
    /// </summary>
    public override string ToString() => ToString(DurationFormats.ISO, DurationFormatter.Instance);

    /// <summary>
    ///     Returns the string representation of the duration using the specified format.
    ///     Supported formats: <see cref="DurationFormats.ISO" />, <see cref="DurationFormats.Human" />,
    ///     <see cref="DurationFormats.Bare" />, or custom format strings like
    ///     <see cref="DurationFormats.HoursMinutesSeconds" />.
    /// </summary>
    public string ToString(string? format, IFormatProvider? formatProvider) => ((IFormattable)this).ToString(format, formatProvider);

    string IFormattable.ToString(string? format, IFormatProvider? formatProvider)
    {
#if !NETSTANDARD2_0
        // Use stackalloc to avoid heap allocation for the formatting buffer.
        // 256 chars is sufficient for all standard ISO 8601 duration representations.
        Span<char> buffer = stackalloc char[256];
        if (TryFormat(buffer, out var charsWritten, format.AsSpan(), formatProvider)) return buffer.Slice(0, charsWritten).ToString();
#endif

        // Fallback for custom formatters or when buffer is insufficient
        var sb = new StringBuilder();
        if (Negative) sb.Append('-');
        sb.Append("P");
        if (Years > 0) sb.Append($"{Years}Y");
        if (Months > 0) sb.Append($"{Months}M");
        if (Weeks > 0) sb.Append($"{Weeks}W");
        if (Days > 0) sb.Append($"{Days}D");
        if (Hours > 0 || Minutes > 0 || Seconds > 0)
        {
            sb.Append("T");
            if (Hours > 0) sb.Append($"{Hours}H");
            if (Minutes > 0) sb.Append($"{Minutes}M");
            if (Seconds > 0) sb.Append($"{Seconds}S");
        }

        return sb.ToString();
    }

#if !NETSTANDARD2_0
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        provider ??= DurationFormatter.Instance;
        if (provider.GetFormat(typeof(ICustomFormatter)) is ICustomFormatter formatter)
        {
            // Note: ICustomFormatter doesn't support Span<char> directly, 
            // so we might need a workaround for custom formatters.
        }

        // Implementation for standard ISO/custom formats
        return DurationFormatter.TryFormat(this, destination, out charsWritten, format);
    }
#endif

    public DateTime Apply(DateTime start)
    {
        var multiplier = Negative ? -1 : 1;
        return start.AddYears(Years * multiplier).AddMonths(Months * multiplier).AddDays((Weeks * 7 + Days) * multiplier)
            .AddHours(Hours * multiplier).AddMinutes(Minutes * multiplier).AddSeconds(Seconds * multiplier);
    }

    public static Duration Parse(string s) => Parse(s, null);
    public static Duration Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static Duration Parse(ReadOnlySpan<char> s) => Parse(s, null);
    public static Duration Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out var result)) return result;
        throw new FormatException("Invalid duration format.");
    }

    public static bool TryParse(string? s, out Duration result) => TryParse(s, null, out result);
    public static bool TryParse(string? s, IFormatProvider? provider, out Duration result) => TryParse(s.AsSpan(), provider, out result);

    public static Duration ParseExact(string s, string format, IFormatProvider? provider)
    {
        if (TryParseExactString(s, format, provider, out var result)) return result;
        throw new FormatException($"Input string was not in the correct format for the specified format '{format}'.");
    }

    public static bool TryParseExactString(string s, string format, IFormatProvider? provider, out Duration result)
        => TryParseExact(s.AsSpan(), format, provider, out result);

    public static bool TryParseExact(ReadOnlySpan<char> s, string format, IFormatProvider? provider, out Duration result)
    {
        result = default;
        return format switch
        {
            DurationFormats.ISO => TryParseIso8601(s, out result),
            DurationFormats.Human => TryParseHumanReadable(s, out result),
            _ => false
        };
    }


    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Duration result)
    {
        // Try ISO 8601 first
        if (TryParseIso8601(s, out result)) return true;

        // Try human-readable
        if (TryParseHumanReadable(s, out result)) return true;

        return false;
    }

    private static bool TryParseIso8601(ReadOnlySpan<char> s, out Duration result)
    {
        result = default;
        var span = s;

        var isNegative = ParserHelper.TryConsumeChar(ref span, '-');
        if (!ParserHelper.TryConsumeChar(ref span, 'P')) return false;

        int years = 0, months = 0, weeks = 0, days = 0, hours = 0, minutes = 0;
        long seconds = 0;

        // Handle date parts
        while (span.Length > 0 && span[0] != 'T')
        {
            if (!ParserHelper.TryParseDigits(ref span, out var value)) return false;
            if (span.Length == 0) return false;

            var unit = span[0];
            span = span.Slice(1);

            switch (unit)
            {
                case 'Y': years = (int)value; break;
                case 'M': months = (int)value; break;
                case 'W': weeks = (int)value; break;
                case 'D': days = (int)value; break;
                default: return false;
            }
        }

        // Handle time parts
        if (ParserHelper.TryConsumeChar(ref span, 'T'))
            while (span.Length > 0)
            {
                if (!ParserHelper.TryParseDigits(ref span, out var value)) return false;
                if (span.Length == 0) return false;

                var unit = span[0];
                span = span.Slice(1);

                switch (unit)
                {
                    case 'H': hours = (int)value; break;
                    case 'M': minutes = (int)value; break;
                    case 'S': seconds = value; break;
                    default: return false;
                }
            }

        result = new Duration(years, months, weeks, days, hours, minutes, seconds);
        if (isNegative) result = result.Negate();
        return true;
    }

    private static bool TryParseHumanReadable(ReadOnlySpan<char> s, out Duration result)
    {
        result = default;
        var span = s;
        int days = 0, hours = 0, minutes = 0;
        long seconds = 0;

        while (span.Length > 0)
        {
            if (!ParserHelper.TryParseDigits(ref span, out var value)) return false;
            if (span.Length == 0) return false;

            var unit = span[0];
            span = span.Slice(1);

            switch (unit)
            {
                case 'd': days = (int)value; break;
                case 'h': hours = (int)value; break;
                case 'm': minutes = (int)value; break;
                case 's': seconds = value; break;
                default: return false;
            }
        }

        result = new Duration(0, 0, 0, days, hours, minutes, seconds);
        return true;
    }

    public Duration Negate() => new(-Years, -Months, -Weeks, -Days, -Hours, -Minutes, -Seconds);
}