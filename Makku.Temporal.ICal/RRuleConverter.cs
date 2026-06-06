using System;
using Ical.Net.DataTypes;
using Makku.Temporal;

namespace Makku.Temporal.ICal;

/// <summary>
/// Provides extension methods to convert between Ical.Net RecurrencePattern and Makku.Temporal.RecurringInterval.
/// </summary>
public static class RRuleConverter
{
    /// <summary>
    /// Converts an Ical.Net RecurrencePattern to a Makku.Temporal.Recurrence.
    /// </summary>
    public static Recurrence ToRecurringInterval(this RecurrencePattern pattern, Interval baseInterval)
    {
        // Simple mapping
        int? count = pattern.Count > 0 ? pattern.Count : null;
        return new Recurrence(count, baseInterval);
    }
}
