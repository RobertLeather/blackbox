namespace bb.domain;

/// <summary>
/// How often a <see cref="ScheduleTrigger"/> fires.
/// </summary>
public enum ScheduleRecurrence
{
    /// <summary>Fire once at <see cref="ScheduleTrigger.ScheduledAt"/>.</summary>
    Once = 0,

    /// <summary>Fire every day at the time-of-day from <see cref="ScheduleTrigger.ScheduledAt"/>.</summary>
    Daily = 1,

    /// <summary>Fire on selected <see cref="ScheduleTrigger.DaysOfWeek"/> at the time-of-day from <see cref="ScheduleTrigger.ScheduledAt"/>.</summary>
    Weekly = 2,
}
