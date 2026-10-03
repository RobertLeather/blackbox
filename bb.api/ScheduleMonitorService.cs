using bb.domain;

namespace bb.api;

/// <summary>
/// Polls <see cref="bb.db.ScheduleTriggerTable"/> and enqueues jobs when triggers are due.
/// </summary>
public sealed class ScheduleMonitorService : BackgroundService
{
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromSeconds(15);

    private readonly bb.db.ScheduleTriggerTable _triggers;
    private readonly JobFactory _jobs;
    private readonly ILogger<ScheduleMonitorService> _logger;
    private readonly TimeSpan _pollInterval;

    public ScheduleMonitorService(
        bb.db.ScheduleTriggerTable triggers,
        JobFactory jobs,
        ILogger<ScheduleMonitorService> logger)
        : this(triggers, jobs, logger, DefaultPollInterval)
    {
    }

    internal ScheduleMonitorService(
        bb.db.ScheduleTriggerTable triggers,
        JobFactory jobs,
        ILogger<ScheduleMonitorService> logger,
        TimeSpan pollInterval)
    {
        _triggers = triggers;
        _jobs = jobs;
        _logger = logger;
        _pollInterval = pollInterval <= TimeSpan.Zero ? DefaultPollInterval : pollInterval;
    }

    protected override async System.Threading.Tasks.Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Schedule monitor started (poll every {Interval}).", _pollInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ProcessDueTriggers(DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Schedule monitor tick failed.");
            }

            try
            {
                await System.Threading.Tasks.Task.Delay(_pollInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation("Schedule monitor stopped.");
    }

    /// <summary>
    /// Finds due triggers, creates jobs, and advances each schedule. Exposed for tests.
    /// </summary>
    internal int ProcessDueTriggers(DateTime utcNow)
    {
        var due = _triggers.GetDue(utcNow);
        var fired = 0;

        foreach (var trigger in due.OrderBy(item => item.NextRunAt))
        {
            try
            {
                FireTrigger(trigger, utcNow);
                fired++;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to fire schedule {ScheduleId} ({ScheduleName}).",
                    trigger.Id,
                    trigger.Name);
            }
        }

        if (fired > 0)
        {
            _logger.LogInformation("Schedule monitor enqueued {Count} job(s).", fired);
        }

        return fired;
    }

    private void FireTrigger(ScheduleTrigger trigger, DateTime utcNow)
    {
        var job = _jobs.Create(new CreateJobRequest
        {
            TaskId = trigger.TaskId,
            UserId = trigger.UserId,
            Name = string.IsNullOrWhiteSpace(trigger.JobName) ? null : trigger.JobName,
        });

        trigger.LastRunAt = utcNow;
        trigger.LastJobId = job.Id;
        trigger.NextRunAt = ScheduleCalculator.ComputeNextRun(trigger, utcNow, afterFire: true);
        if (trigger.NextRunAt is null)
        {
            trigger.IsEnabled = false;
        }

        _triggers.Update(trigger.Id, trigger);
    }
}
