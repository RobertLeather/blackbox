using bb.domain;

namespace bb.api;

public class ScheduleTriggerFactory
{
    private readonly bb.db.ScheduleTriggerTable _triggers;
    private readonly bb.db.TaskTable _tasks;
    private readonly bb.db.UserTable _users;

    public ScheduleTriggerFactory(
        bb.db.ScheduleTriggerTable triggers,
        bb.db.TaskTable tasks,
        bb.db.UserTable users)
    {
        _triggers = triggers;
        _tasks = tasks;
        _users = users;
    }

    public IReadOnlyList<ScheduleTrigger> GetAll() => _triggers.GetAll();

    public ScheduleTrigger? GetById(Guid scheduleId) => _triggers.GetById(scheduleId);

    public ScheduleTrigger Create(ScheduleTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        NormalizeAndValidate(trigger, DateTime.UtcNow);

        _triggers.Create(trigger);
        return trigger;
    }

    public ScheduleTrigger? Update(Guid scheduleId, ScheduleTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        if (_triggers.GetById(scheduleId) is null)
        {
            return null;
        }

        NormalizeAndValidate(trigger, DateTime.UtcNow);
        _triggers.Update(scheduleId, trigger);
        return trigger;
    }

    public bool Delete(Guid scheduleId)
    {
        if (_triggers.GetById(scheduleId) is null)
        {
            return false;
        }

        _triggers.Delete(scheduleId);
        return true;
    }

    private void NormalizeAndValidate(ScheduleTrigger trigger, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(trigger.Name))
        {
            throw new InvalidOperationException("Schedule name is required.");
        }

        trigger.Name = trigger.Name.Trim();
        trigger.JobName = trigger.JobName?.Trim() ?? "";

        if (_tasks.GetById(trigger.TaskId) is null)
        {
            throw new InvalidOperationException($"Task '{trigger.TaskId}' was not found.");
        }

        if (_users.GetById(trigger.UserId) is null)
        {
            throw new InvalidOperationException($"User '{trigger.UserId}' was not found.");
        }

        if (trigger.ScheduledAt == default)
        {
            throw new InvalidOperationException("ScheduledAt is required.");
        }

        trigger.ScheduledAt = trigger.ScheduledAt.Kind switch
        {
            DateTimeKind.Utc => trigger.ScheduledAt,
            DateTimeKind.Local => trigger.ScheduledAt.ToUniversalTime(),
            _ => DateTime.SpecifyKind(trigger.ScheduledAt, DateTimeKind.Utc),
        };

        if (trigger.Recurrence == ScheduleRecurrence.Weekly && trigger.DaysOfWeek == ScheduleDays.None)
        {
            throw new InvalidOperationException("Weekly schedules require at least one day of week.");
        }

        if (trigger.Recurrence != ScheduleRecurrence.Weekly)
        {
            trigger.DaysOfWeek = ScheduleDays.None;
        }

        if (!trigger.IsEnabled)
        {
            trigger.NextRunAt = null;
            return;
        }

        trigger.NextRunAt = ScheduleCalculator.ComputeInitialNextRun(trigger, utcNow);
        if (trigger.NextRunAt is null && trigger.Recurrence == ScheduleRecurrence.Once)
        {
            throw new InvalidOperationException("One-shot schedules must have a ScheduledAt in the future.");
        }
    }
}
