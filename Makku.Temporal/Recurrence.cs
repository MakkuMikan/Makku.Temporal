using System;
using System.Collections.Generic;
using System.Globalization;
using Makku.Temporal.Internal;

namespace Makku.Temporal;

/// <summary>
///     Represents a recurring time interval (e.g., R/P1D).
/// </summary>
#if NETSTANDARD2_0
public readonly struct Recurrence : IEquatable<Recurrence>, IFormattable, IRecurrence
#else
public readonly struct Recurrence : IEquatable<Recurrence>, IFormattable, ISpanFormattable, IRecurrence
#endif
{
    /// <summary>
    ///     Gets the number of repetitions. Returns null if infinite.
    /// </summary>
    public int? Count { get; }

    /// <summary>
    ///     Gets the underlying interval.
    /// </summary>
    public Interval Interval { get; }

    /// <summary>
    ///     Initializes a new instance of <see cref="Recurrence" />.
    /// </summary>
    public Recurrence(int? count, Interval interval)
    {
        Count = count;
        Interval = interval;
    }

    /// <summary>
    ///     Returns true if the interval repeats infinitely.
    /// </summary>
    public bool IsInfinite => Count == null;

    /// <summary>
    /// Lazily enumerates occurrences of this interval starting from the given time.
    /// </summary>
    /// <param name="start">The starting point for enumeration.</param>
    /// <param name="timeZone">Optional timezone for calendar-aware calculations.</param>
    /// <param name="policy">Optional safety policy for enumeration.</param>
    /// <returns>An enumerable of occurrence dates.</returns>
    public IEnumerable<DateTimeOffset> EnumerateOccurrences(DateTimeOffset start, TimeZoneInfo? timeZone = null, RecurrencePolicy? policy = null)
    {
        policy ??= RecurrencePolicy.Default;
        var generated = 0;
        var current = start;
        var duration = Interval.GetDuration();
        var endLimit = start.AddYears(policy.MaxYears);

        while ((Count == null || generated < Count) && current < endLimit)
        {
            if (generated >= policy.MaxOccurrences)
                throw new InvalidOperationException(
                    $"Safety limit of {policy.MaxOccurrences} occurrences reached.");

            yield return current;

            // Apply interval duration
            if (timeZone != null)
            {
                // Calendar-aware addition: Convert to TZ, apply, convert back
                var dateTimeInZone = TimeZoneInfo.ConvertTime(current, timeZone).DateTime;
                var nextDateTimeInZone = duration.Apply(dateTimeInZone);
                current = new DateTimeOffset(nextDateTimeInZone, timeZone.GetUtcOffset(nextDateTimeInZone));
            }
            else
            {
                // Physical addition
                current = current.Add(TimeSpan.FromTicks(duration.Ticks));
            }

            generated++;
        }
    }


    /// <summary>
    ///     Shifts the recurring interval by the specified duration.
    /// </summary>
    public Recurrence Add(Duration duration) => new(Count, Interval.Add(duration));

    public bool Equals(Recurrence other) => Count == other.Count && Interval.Equals(other.Interval);
    public override bool Equals(object? obj) => obj is Recurrence other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            var hash = 17;
            hash = hash * 31 + (Count?.GetHashCode() ?? 0);
            hash = hash * 31 + Interval.GetHashCode();
            return hash;
        }
    }

    public override string ToString() => ToString("G", CultureInfo.CurrentCulture);

    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        format ??= TemporalFormats.Iso;

        return format switch
        {
            TemporalFormats.Iso => Count.HasValue ? $"R{Count}/{Interval.ToString(format, formatProvider)}" : $"R/{Interval.ToString(format, formatProvider)}",
            TemporalFormats.HumanCompact => Count.HasValue ? $"Every {Interval}" : "Continuously",
            TemporalFormats.HumanDetailed => Count.HasValue ? $"Repeats {Count} times, {Interval}" : $"Repeats indefinitely, {Interval}",
            _ => throw new FormatException($"Format '{format}' is not supported.")
        };
    }

#if !NETSTANDARD2_0
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        var formatted = ((IFormattable)this).ToString(format.ToString(), provider);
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

    public static Recurrence ParseExact(string s, string format, IFormatProvider? provider)
    {
        if (TryParseExact(s, format, provider, out var result)) return result;
        throw new FormatException($"Input string was not in the correct format for the specified format '{format}'.");
    }

    public static bool TryParseExact(string s, string format, IFormatProvider? provider, out Recurrence result)
        => TryParseExactSpan(s.AsSpan(), format, provider, out result);

    private static bool TryParseExactSpan(ReadOnlySpan<char> s, string format, IFormatProvider? provider, out Recurrence result)
        =>
            // For Recurrence, simple parsing works
            TryParse(s, provider, out result);

    public static Recurrence Parse(string s) => Parse(s, null);
    public static Recurrence Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    public static Recurrence Parse(ReadOnlySpan<char> s) => Parse(s, null);
    public static Recurrence Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        if (TryParse(s, provider, out var result)) return result;
        throw new FormatException("Invalid recurring interval format.");
    }

    public static bool TryParse(string? s, out Recurrence result) => TryParse(s, null, out result);
    public static bool TryParse(string? s, IFormatProvider? provider, out Recurrence result) => TryParse(s.AsSpan(), provider, out result);

    public static bool TryParse(ReadOnlySpan<char> s, out Recurrence result) => TryParse(s, null, out result);
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Recurrence result)
    {
        result = default;
        var span = s;

        if (!ParserHelper.TryConsumeChar(ref span, 'R')) return false;

        int? count = null;
        if (ParserHelper.TryParseDigits(ref span, out var countVal)) count = (int)countVal;

        if (!ParserHelper.TryConsumeChar(ref span, '/')) return false;

        if (Interval.TryParse(span, provider, out var interval))
        {
            result = new Recurrence(count, interval);
            return true;
        }

        return false;
    }
}