using System;

namespace Makku.Temporal.Internal;

internal static class ParserHelper
{
    /// <summary>
    ///     Parses digits from the span. Uses <c>ref</c> to modify the span in-place,
    ///     advancing it past the consumed digits to avoid unnecessary re-allocation.
    /// </summary>
    public static bool TryParseDigits(ref ReadOnlySpan<char> span, out long value)
    {
        value = 0;
        var consumed = 0;
        for (var i = 0; i < span.Length; i++)
        {
            var digit = (uint)(span[i] - '0');
            if (digit <= 9)
            {
                // Basic overflow check
                if (value > (long.MaxValue - digit) / 10)
                {
                    value = 0;
                    return false;
                }

                value = value * 10 + digit;
                consumed++;
            }
            else
            {
                break;
            }
        }

        if (consumed == 0) return false;
        span = span.Slice(consumed);
        return true;
    }

    /// <summary>
    ///     Consumes a character if it matches the expected char.
    ///     Uses <c>ref</c> to advance the span in-place if consumed.
    /// </summary>
    public static bool TryConsumeChar(ref ReadOnlySpan<char> span, char c)
    {
        if (span.Length > 0 && span[0] == c)
        {
            span = span.Slice(1);
            return true;
        }

        return false;
    }
}