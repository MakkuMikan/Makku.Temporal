using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Makku.Temporal;

public static class DurationFormats
{
    public const string ISO = "I";
    public const string Human = "H";
    public const string Bare = "B";
    public const string HoursMinutesSeconds = "h:m:s";
}

public class DurationFormatter : IFormatProvider, ICustomFormatter
{
    public static readonly DurationFormatter Instance = new();

    public string Format(string? format, object? arg, IFormatProvider? formatProvider)
    {
        if (arg is not Duration duration) return HandleOtherFormats(format, arg);

        format ??= DurationFormats.ISO;

        if (format.Contains(':') || format.Contains('h') || format.Contains('m') || format.Contains('s'))
            return FormatCustom(duration, format);

        return format switch
        {
            DurationFormats.ISO => FormatIso(duration),
            DurationFormats.Human => ToReadableString(duration),
            DurationFormats.Bare => ToBareReadableString(duration),
            _ => throw new FormatException($"The format '{format}' is not supported.")
        };
    }

    public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;

    public static bool TryFormat(Duration duration, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format)
    {
        // Custom format strings currently allocate temporarily.
        if (format.Contains("h:m:s".AsSpan(), StringComparison.Ordinal))
        {
            var sb = new StringBuilder();
            sb.Append(duration.Hours);
            sb.Append(':');
            sb.Append(duration.Minutes);
            sb.Append(':');
            sb.Append(duration.Seconds);

            if (sb.Length > destination.Length)
            {
                charsWritten = 0;
                return false;
            }

            sb.ToString().AsSpan().CopyTo(destination);
            charsWritten = sb.Length;
            return true;
        }

        // Optimized ISO formatting
        var written = 0;
        if (duration.Negative && TryWriteChar('-', destination, ref written, out _))
        {
            charsWritten = written;
            return false;
        }

        if (TryWriteChar('P', destination, ref written, out _))
        {
            charsWritten = written;
            return false;
        }

        if (duration.Years > 0 && TryWrite(destination, ref written, duration.Years, 'Y', out _))
        {
            charsWritten = written;
            return false;
        }

        if (duration.Months > 0 && TryWrite(destination, ref written, duration.Months, 'M', out _))
        {
            charsWritten = written;
            return false;
        }

        if (duration.Weeks > 0 && TryWrite(destination, ref written, duration.Weeks, 'W', out _))
        {
            charsWritten = written;
            return false;
        }

        if (duration.Days > 0 && TryWrite(destination, ref written, duration.Days, 'D', out _))
        {
            charsWritten = written;
            return false;
        }

        if (duration.Hours > 0 || duration.Minutes > 0 || duration.Seconds > 0)
        {
            if (TryWriteChar('T', destination, ref written, out _))
            {
                charsWritten = written;
                return false;
            }

            if (duration.Hours > 0 && TryWrite(destination, ref written, duration.Hours, 'H', out _))
            {
                charsWritten = written;
                return false;
            }

            if (duration.Minutes > 0 && TryWrite(destination, ref written, duration.Minutes, 'M', out _))
            {
                charsWritten = written;
                return false;
            }

            if (duration.Seconds > 0 && TryWrite(destination, ref written, duration.Seconds, 'S', out _))
            {
                charsWritten = written;
                return false;
            }
        }

        charsWritten = written;
        return true;

        static bool TryWriteChar(char c, Span<char> dest, ref int written, out bool overflow)
        {
            if (written >= dest.Length)
            {
                overflow = true;
                return true;
            }

            dest[written++] = c;
            overflow = false;
            return false;
        }

        static bool TryWrite(Span<char> dest, ref int written, long value, char unit, out bool overflow)
        {
            var s = value.ToString();
            if (written + s.Length + 1 > dest.Length)
            {
                overflow = true;
                return true;
            }

            s.AsSpan().CopyTo(dest.Slice(written));
            written += s.Length;
            dest[written++] = unit;
            overflow = false;
            return false;
        }
    }

    private static string FormatCustom(Duration duration, string format)
    {
        var sb = new StringBuilder();
        var escaping = false;
        for (var i = 0; i < format.Length; i++)
        {
            var c = format[i];
            if (c == '\'')
            {
                escaping = !escaping;
                continue;
            }

            if (escaping)
            {
                sb.Append(c);
                continue;
            }

            // Simple token detection for padded and unpadded components
            if (i + 1 < format.Length && IsToken(c) && format[i + 1] == c)
            {
                sb.Append(GetTokenValue(duration, c, true));
                i++;
            }
            else if (IsToken(c))
            {
                sb.Append(GetTokenValue(duration, c, false));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static bool IsToken(char c) => c is 'Y' or 'M' or 'W' or 'D' or 'H' or 'm' or 's';

    private static string GetTokenValue(Duration duration, char token, bool padded)
    {
        long val = token switch
        {
            'Y' => duration.Years,
            'M' => duration.Months,
            'W' => duration.Weeks,
            'D' => duration.Days,
            'H' => duration.Hours,
            'm' => duration.Minutes,
            's' => duration.Seconds,
            _ => 0
        };
        return padded ? val.ToString("D2") : val.ToString();
    }

    private static string FormatIso(Duration duration)
    {
        var sb = new StringBuilder();
        if (duration.Negative) sb.Append('-');
        sb.Append("P");
        if (duration.Years > 0) sb.Append($"{duration.Years}Y");
        if (duration.Months > 0) sb.Append($"{duration.Months}M");
        if (duration.Weeks > 0) sb.Append($"{duration.Weeks}W");
        if (duration.Days > 0) sb.Append($"{duration.Days}D");
        if (duration.Hours > 0 || duration.Minutes > 0 || duration.Seconds > 0)
        {
            sb.Append("T");
            if (duration.Hours > 0) sb.Append($"{duration.Hours}H");
            if (duration.Minutes > 0) sb.Append($"{duration.Minutes}M");
            if (duration.Seconds > 0) sb.Append($"{duration.Seconds}S");
        }

        return sb.ToString();
    }

    private static string HandleOtherFormats(string? format, object? arg)
    {
        if (arg is IFormattable formattable) return formattable.ToString(format, CultureInfo.CurrentCulture);
        return arg?.ToString() ?? string.Empty;
    }

    // --- COMPONENTS ---

    private static string[] GetStringComponents(Duration duration)
    {
        var absTicks = Math.Abs(duration.Ticks);
        var days = absTicks / (10_000_000L * 60 * 60 * 24);
        var hours = absTicks % (10_000_000L * 60 * 60 * 24) / (10_000_000L * 60 * 60);
        var minutes = absTicks % (10_000_000L * 60 * 60) / (10_000_000L * 60);
        var seconds = absTicks % (10_000_000L * 60) / 10_000_000L;

        var components = new List<string>();
        if (days > 0) components.Add(Pluralise(days, "Day"));
        if (hours > 0) components.Add(Pluralise(hours, "Hour"));
        if (minutes > 0) components.Add(Pluralise(minutes, "Minute"));
        if (seconds > 0) components.Add(Pluralise(seconds, "Second"));

        return components.ToArray();

        static string Pluralise(long value, string singular)
        {
            return value == 0 ? string.Empty : $"{value} {singular}{(value == 1 ? "" : "s")}";
        }
    }

    private static string ToBareReadableString(Duration duration)
    {
        var components = GetStringComponents(duration);
        return string.Join(", ", components.Where(c => !string.IsNullOrWhiteSpace(c)));
    }

    private static string ToReadableString(Duration duration)
    {
        var timeDiff = ToBareReadableString(duration);
        return duration.Negative ? $"{timeDiff} ago" : $"In {timeDiff}";
    }
}