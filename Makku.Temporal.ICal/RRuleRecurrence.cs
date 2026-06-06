using System;
using System.Collections.Generic;
using System.Linq;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Makku.Temporal;

namespace Makku.Temporal.ICal;

/// <summary>
/// Implements <see cref="IRecurrence"/> using Ical.Net RRULE patterns.
/// </summary>
public readonly struct RRuleRecurrence : IRecurrence
{
    private readonly RecurrencePattern _pattern;
    private readonly DateTimeOffset _start;

    public RRuleRecurrence(RecurrencePattern pattern, DateTimeOffset start)
    {
        _pattern = pattern;
        _start = start;
    }

    public IEnumerable<DateTimeOffset> EnumerateOccurrences(DateTimeOffset start, TimeZoneInfo? timeZone = null, RecurrencePolicy? policy = null)
    {
        policy ??= RecurrencePolicy.Default;
        var calendarEvent = new CalendarEvent
        {
            Start = new CalDateTime(_start.DateTime),
            RecurrenceRules = new List<RecurrencePattern> { _pattern }
        };

        var end = start.AddYears(policy.MaxYears);
        
        return calendarEvent.GetOccurrences(new CalDateTime(start.DateTime))
            .Take(policy.MaxOccurrences)
            .Select(o => 
            {
                var dt = o.Period.StartTime.Value;
                // If a timeZone is provided, calculate the correct offset at that moment.
                // Otherwise, fall back to the start offset for linear arithmetic.
                var offset = timeZone != null ? timeZone.GetUtcOffset(dt) : start.Offset;
                return new DateTimeOffset(dt, offset);
            })
            .Where(o => o < end);
    }
}
