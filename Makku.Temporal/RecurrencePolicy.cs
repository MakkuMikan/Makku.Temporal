namespace Makku.Temporal;

/// <summary>
/// Defines safety limits for enumerating temporal recurrences.
/// </summary>
public record RecurrencePolicy(
    int MaxOccurrences = 10000,
    int MaxYears = 100)
{
    /// <summary>
    /// Gets the default recurrence policy.
    /// </summary>
    public static readonly RecurrencePolicy Default = new();
}
