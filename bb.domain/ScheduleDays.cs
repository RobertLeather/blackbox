namespace bb.domain;

/// <summary>
/// Bitmask of weekdays for weekly <see cref="ScheduleTrigger"/> recurrence.
/// </summary>
[Flags]
public enum ScheduleDays
{
    None = 0,
    Sunday = 1,
    Monday = 2,
    Tuesday = 4,
    Wednesday = 8,
    Thursday = 16,
    Friday = 32,
    Saturday = 64,
}
