using System;
using System.Collections.Generic;

namespace Makku.Temporal;

/// <summary>
/// Defines a contract for temporal recurrence patterns.
/// </summary>
public interface IRecurrence
{
    /// <summary>
    /// Lazily enumerates occurrences of this recurrence starting from the given time.
    /// </summary>
    IEnumerable<DateTimeOffset> EnumerateOccurrences(DateTimeOffset start, TimeZoneInfo? timeZone = null, RecurrencePolicy? policy = null);
}
