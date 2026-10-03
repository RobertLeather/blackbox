namespace bb.domain;

/// <summary>
/// User-defined schedule that creates and enqueues a job when its next run time is reached.
/// </summary>
public record ScheduleTrigger
{
    public required Guid Id { get; set; }

    /// <summary>Display name shown on the Schedule page.</summary>
    public required string Name { get; set; }

    /// <summary>Task blueprint used when the schedule fires.</summary>
    public required Guid TaskId { get; set; }

    /// <summary>User attributed on jobs created by this schedule.</summary>
    public required Guid UserId { get; set; }

    /// <summary>Optional job name template. Empty uses the task title.</summary>
    public string JobName { get; set; } = "";

    public ScheduleRecurrence Recurrence { get; set; } = ScheduleRecurrence.Once;

    /// <summary>
    /// For <see cref="ScheduleRecurrence.Once"/>: UTC fire time.
    /// For Daily/Weekly: reference UTC datetime whose time-of-day is reused on each run.
    /// </summary>
    public DateTime ScheduledAt { get; set; }

    /// <summary>Weekday bitmask used when <see cref="Recurrence"/> is Weekly.</summary>
    public ScheduleDays DaysOfWeek { get; set; } = ScheduleDays.None;

    public bool IsEnabled { get; set; } = true;

    /// <summary>Next UTC fire time monitored by the API. Null when disabled or exhausted (Once after fire).</summary>
    public DateTime? NextRunAt { get; set; }

    public DateTime? LastRunAt { get; set; }

    /// <summary>Most recent job created by this trigger.</summary>
    public Guid? LastJobId { get; set; }

    public DateTime CreatedAt { get; set; }
}
