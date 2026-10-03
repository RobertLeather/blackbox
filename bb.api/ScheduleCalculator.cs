using bb.domain;

namespace bb.api;

/// <summary>
/// Pure helpers for computing the next fire time of a <see cref="ScheduleTrigger"/>.
/// </summary>
public static class ScheduleCalculator
{
    public static DateTime? ComputeInitialNextRun(ScheduleTrigger trigger, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        return ComputeNextRun(trigger, utcNow, afterFire: false);
    }

    /// <summary>
    /// Computes the next run after a successful fire (or the initial next run when <paramref name="afterFire"/> is false).
    /// Returns null when the schedule is exhausted (Once after fire).
    /// </summary>
    public static DateTime? ComputeNextRun(ScheduleTrigger trigger, DateTime utcNow, bool afterFire)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        var scheduledAt = EnsureUtc(trigger.ScheduledAt);
        var now = EnsureUtc(utcNow);
        var timeOfDay = scheduledAt.TimeOfDay;

        return trigger.Recurrence switch
        {
            ScheduleRecurrence.Once => afterFire
                ? null
                : scheduledAt > now ? scheduledAt : null,
            ScheduleRecurrence.Daily => NextDaily(timeOfDay, now, afterFire),
            ScheduleRecurrence.Weekly => NextWeekly(trigger.DaysOfWeek, timeOfDay, now, afterFire),
            _ => throw new InvalidOperationException($"Unsupported recurrence '{trigger.Recurrence}'."),
        };
    }

    private static DateTime? NextDaily(TimeSpan timeOfDay, DateTime utcNow, bool afterFire)
    {
        var candidate = utcNow.Date.Add(timeOfDay);
        if (afterFire || candidate <= utcNow)
        {
            candidate = candidate.AddDays(1);
        }

        return DateTime.SpecifyKind(candidate, DateTimeKind.Utc);
    }

    private static DateTime? NextWeekly(ScheduleDays days, TimeSpan timeOfDay, DateTime utcNow, bool afterFire)
    {
        if (days == ScheduleDays.None)
        {
            throw new InvalidOperationException("Weekly schedules require at least one day of week.");
        }

        // Search up to 8 days so we always find the next matching weekday.
        for (var offset = 0; offset <= 7; offset++)
        {
            var day = utcNow.Date.AddDays(offset);
            if (!IsDaySelected(days, day.DayOfWeek))
            {
                continue;
            }

            var candidate = DateTime.SpecifyKind(day.Add(timeOfDay), DateTimeKind.Utc);
            if (afterFire)
            {
                if (candidate > utcNow)
                {
                    return candidate;
                }

                continue;
            }

            if (candidate > utcNow)
            {
                return candidate;
            }
        }

        return null;
    }

    public static bool IsDaySelected(ScheduleDays days, DayOfWeek dayOfWeek)
    {
        var flag = dayOfWeek switch
        {
            DayOfWeek.Sunday => ScheduleDays.Sunday,
            DayOfWeek.Monday => ScheduleDays.Monday,
            DayOfWeek.Tuesday => ScheduleDays.Tuesday,
            DayOfWeek.Wednesday => ScheduleDays.Wednesday,
            DayOfWeek.Thursday => ScheduleDays.Thursday,
            DayOfWeek.Friday => ScheduleDays.Friday,
            DayOfWeek.Saturday => ScheduleDays.Saturday,
            _ => ScheduleDays.None,
        };

        return days.HasFlag(flag);
    }

    public static ScheduleDays ToScheduleDay(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Sunday => ScheduleDays.Sunday,
        DayOfWeek.Monday => ScheduleDays.Monday,
        DayOfWeek.Tuesday => ScheduleDays.Tuesday,
        DayOfWeek.Wednesday => ScheduleDays.Wednesday,
        DayOfWeek.Thursday => ScheduleDays.Thursday,
        DayOfWeek.Friday => ScheduleDays.Friday,
        DayOfWeek.Saturday => ScheduleDays.Saturday,
        _ => ScheduleDays.None,
    };

    private static DateTime EnsureUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        };
}
