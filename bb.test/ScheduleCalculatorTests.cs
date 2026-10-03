using bb.api;
using bb.domain;

namespace bb.test;

[TestClass]
public sealed class ScheduleCalculatorTests
{
    [TestMethod]
    public void Once_returns_scheduled_at_when_in_future()
    {
        var now = new DateTime(2026, 4, 1, 10, 0, 0, DateTimeKind.Utc);
        var scheduled = now.AddHours(2);
        var trigger = CreateTrigger(ScheduleRecurrence.Once, scheduled);

        var next = ScheduleCalculator.ComputeInitialNextRun(trigger, now);

        Assert.AreEqual(scheduled, next);
    }

    [TestMethod]
    public void Once_returns_null_after_fire()
    {
        var now = new DateTime(2026, 4, 1, 10, 0, 0, DateTimeKind.Utc);
        var trigger = CreateTrigger(ScheduleRecurrence.Once, now.AddMinutes(-1));

        var next = ScheduleCalculator.ComputeNextRun(trigger, now, afterFire: true);

        Assert.IsNull(next);
    }

    [TestMethod]
    public void Daily_advances_to_tomorrow_when_todays_slot_passed()
    {
        var now = new DateTime(2026, 4, 1, 15, 0, 0, DateTimeKind.Utc);
        var scheduled = new DateTime(2026, 3, 1, 9, 30, 0, DateTimeKind.Utc);
        var trigger = CreateTrigger(ScheduleRecurrence.Daily, scheduled);

        var next = ScheduleCalculator.ComputeInitialNextRun(trigger, now);

        Assert.AreEqual(new DateTime(2026, 4, 2, 9, 30, 0, DateTimeKind.Utc), next);
    }

    [TestMethod]
    public void Daily_keeps_today_when_slot_is_still_ahead()
    {
        var now = new DateTime(2026, 4, 1, 8, 0, 0, DateTimeKind.Utc);
        var scheduled = new DateTime(2026, 3, 1, 9, 30, 0, DateTimeKind.Utc);
        var trigger = CreateTrigger(ScheduleRecurrence.Daily, scheduled);

        var next = ScheduleCalculator.ComputeInitialNextRun(trigger, now);

        Assert.AreEqual(new DateTime(2026, 4, 1, 9, 30, 0, DateTimeKind.Utc), next);
    }

    [TestMethod]
    public void Weekly_picks_next_selected_weekday()
    {
        // Wednesday 2026-04-01
        var now = new DateTime(2026, 4, 1, 10, 0, 0, DateTimeKind.Utc);
        var scheduled = new DateTime(2026, 1, 1, 7, 0, 0, DateTimeKind.Utc);
        var trigger = CreateTrigger(
            ScheduleRecurrence.Weekly,
            scheduled,
            ScheduleDays.Friday | ScheduleDays.Monday);

        var next = ScheduleCalculator.ComputeInitialNextRun(trigger, now);

        // Next Friday 2026-04-03 07:00 UTC
        Assert.AreEqual(new DateTime(2026, 4, 3, 7, 0, 0, DateTimeKind.Utc), next);
    }

    [TestMethod]
    public void Weekly_after_fire_skips_current_slot()
    {
        var now = new DateTime(2026, 4, 3, 7, 0, 0, DateTimeKind.Utc); // Friday
        var scheduled = new DateTime(2026, 1, 1, 7, 0, 0, DateTimeKind.Utc);
        var trigger = CreateTrigger(
            ScheduleRecurrence.Weekly,
            scheduled,
            ScheduleDays.Friday | ScheduleDays.Monday);

        var next = ScheduleCalculator.ComputeNextRun(trigger, now, afterFire: true);

        // Next Monday 2026-04-06 07:00 UTC
        Assert.AreEqual(new DateTime(2026, 4, 6, 7, 0, 0, DateTimeKind.Utc), next);
    }

    [TestMethod]
    public void Weekly_without_days_throws()
    {
        var now = DateTime.UtcNow;
        var trigger = CreateTrigger(ScheduleRecurrence.Weekly, now.AddHours(1), ScheduleDays.None);

        Assert.Throws<InvalidOperationException>(() =>
            ScheduleCalculator.ComputeInitialNextRun(trigger, now));
    }

    private static ScheduleTrigger CreateTrigger(
        ScheduleRecurrence recurrence,
        DateTime scheduledAt,
        ScheduleDays days = ScheduleDays.None) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = "test",
            TaskId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Recurrence = recurrence,
            ScheduledAt = scheduledAt,
            DaysOfWeek = days,
            IsEnabled = true,
        };
}
