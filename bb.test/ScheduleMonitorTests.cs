using bb.api;
using bb.domain;
using bb.queue;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Driver;
using Moq;
using RabbitMQ.Client;
using TaskModel = bb.domain.Task;

namespace bb.test;

/// <summary>
/// Integration-style tests for the schedule monitor: due triggers create jobs and advance state.
/// </summary>
[TestClass]
public sealed class ScheduleMonitorTests
{
    [TestMethod]
    public void ProcessDueTriggers_creates_job_and_disables_one_shot_schedule()
    {
        var now = new DateTime(2026, 4, 1, 12, 0, 0, DateTimeKind.Utc);
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var taskStepId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();

        var trigger = new ScheduleTrigger
        {
            Id = scheduleId,
            Name = "one-shot",
            TaskId = taskId,
            UserId = userId,
            JobName = "scheduled-job",
            Recurrence = ScheduleRecurrence.Once,
            ScheduledAt = now.AddMinutes(-1),
            IsEnabled = true,
            NextRunAt = now.AddMinutes(-1),
        };

        ScheduleTrigger? updatedTrigger = null;
        var triggerCollection = new RecordedMongoCollection<ScheduleTrigger>([trigger]);
        triggerCollection.Mock
            .Setup(c => c.ReplaceOne(
                It.IsAny<FilterDefinition<ScheduleTrigger>>(),
                It.IsAny<ScheduleTrigger>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<ScheduleTrigger>, ScheduleTrigger, ReplaceOptions, CancellationToken>(
                (_, item, _, _) => updatedTrigger = item);

        var task = new TaskModel { TaskId = taskId, Title = "Smoke" };
        var step = new TaskStep
        {
            TaskStepId = taskStepId,
            TaskId = taskId,
            StepNumber = 1,
            Title = "echo",
            Command = "echo hi",
        };

        var jobInserts = new List<Job>();
        var jobsCollection = CreateInsertCollectionMock(jobInserts);
        byte[]? publishedBody = null;
        var jobFactory = CreateJobFactory(
            task,
            step,
            jobsCollection.Object,
            body => publishedBody = body);

        var monitor = new ScheduleMonitorService(
            new bb.db.ScheduleTriggerTable(triggerCollection.Object),
            jobFactory,
            NullLogger<ScheduleMonitorService>.Instance);

        var fired = monitor.ProcessDueTriggers(now);

        Assert.AreEqual(1, fired);
        Assert.HasCount(1, jobInserts);
        Assert.AreEqual("scheduled-job", jobInserts[0].Name);
        Assert.AreEqual(taskId, jobInserts[0].TaskId);
        Assert.AreEqual(userId, jobInserts[0].UserId);
        Assert.IsNotNull(publishedBody);
        Assert.IsNotNull(updatedTrigger);
        Assert.IsFalse(updatedTrigger.IsEnabled);
        Assert.IsNull(updatedTrigger.NextRunAt);
        Assert.AreEqual(jobInserts[0].Id, updatedTrigger.LastJobId);
        Assert.AreEqual(now, updatedTrigger.LastRunAt);
    }

    [TestMethod]
    public void ProcessDueTriggers_advances_daily_schedule()
    {
        var now = new DateTime(2026, 4, 1, 9, 0, 0, DateTimeKind.Utc);
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var taskStepId = Guid.NewGuid();

        var trigger = new ScheduleTrigger
        {
            Id = Guid.NewGuid(),
            Name = "daily",
            TaskId = taskId,
            UserId = userId,
            Recurrence = ScheduleRecurrence.Daily,
            ScheduledAt = new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc),
            IsEnabled = true,
            NextRunAt = now,
        };

        ScheduleTrigger? updatedTrigger = null;
        var triggerCollection = new RecordedMongoCollection<ScheduleTrigger>([trigger]);
        triggerCollection.Mock
            .Setup(c => c.ReplaceOne(
                It.IsAny<FilterDefinition<ScheduleTrigger>>(),
                It.IsAny<ScheduleTrigger>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<ScheduleTrigger>, ScheduleTrigger, ReplaceOptions, CancellationToken>(
                (_, item, _, _) => updatedTrigger = item);

        var task = new TaskModel { TaskId = taskId, Title = "Daily task" };
        var step = new TaskStep
        {
            TaskStepId = taskStepId,
            TaskId = taskId,
            StepNumber = 1,
            Title = "echo",
            Command = "echo daily",
        };

        var jobInserts = new List<Job>();
        var jobsCollection = CreateInsertCollectionMock(jobInserts);
        var jobFactory = CreateJobFactory(task, step, jobsCollection.Object, _ => { });

        var monitor = new ScheduleMonitorService(
            new bb.db.ScheduleTriggerTable(triggerCollection.Object),
            jobFactory,
            NullLogger<ScheduleMonitorService>.Instance);

        var fired = monitor.ProcessDueTriggers(now);

        Assert.AreEqual(1, fired);
        Assert.IsNotNull(updatedTrigger);
        Assert.IsTrue(updatedTrigger.IsEnabled);
        Assert.AreEqual(new DateTime(2026, 4, 2, 9, 0, 0, DateTimeKind.Utc), updatedTrigger.NextRunAt);
    }

    [TestMethod]
    public void ProcessDueTriggers_skips_when_nothing_due()
    {
        var now = DateTime.UtcNow;
        var collection = new RecordedMongoCollection<ScheduleTrigger>([]);
        var jobFactory = CreateJobFactory(
            new TaskModel { TaskId = Guid.NewGuid(), Title = "unused" },
            new TaskStep
            {
                TaskStepId = Guid.NewGuid(),
                TaskId = Guid.NewGuid(),
                StepNumber = 1,
                Title = "x",
                Command = "echo",
            },
            CreateInsertCollectionMock(new List<Job>()).Object,
            _ => { });

        var monitor = new ScheduleMonitorService(
            new bb.db.ScheduleTriggerTable(collection.Object),
            jobFactory,
            NullLogger<ScheduleMonitorService>.Instance);

        Assert.AreEqual(0, monitor.ProcessDueTriggers(now));
    }

    private static JobFactory CreateJobFactory(
        TaskModel task,
        TaskStep step,
        IMongoCollection<Job> jobs,
        Action<byte[]> onPublish)
    {
        var tasks = new RecordedMongoCollection<TaskModel>([task]);
        var steps = new RecordedMongoCollection<TaskStep>([step]);
        var results = CreateInsertCollectionMock(new List<JobResult>());
        var errors = CreateInsertCollectionMock(new List<JobError>());

        var properties = new Mock<IBasicProperties>();
        properties.SetupAllProperties();
        var channel = new Mock<IModel>();
        channel.SetupGet(c => c.IsOpen).Returns(true);
        channel.Setup(c => c.QueueDeclarePassive(JobManagement.JobQueueName))
            .Returns(new QueueDeclareOk(JobManagement.JobQueueName, 0, 0));
        channel.Setup(c => c.CreateBasicProperties()).Returns(properties.Object);
        channel.Setup(c => c.BasicPublish(
                string.Empty,
                JobManagement.JobQueueName,
                false,
                It.IsAny<IBasicProperties>(),
                It.IsAny<ReadOnlyMemory<byte>>()))
            .Callback<string, string, bool, IBasicProperties, ReadOnlyMemory<byte>>(
                (_, _, _, _, body) => onPublish(body.ToArray()));

        var rabbit = new RabbitMqManager(
            new Mock<IConnection>().Object,
            channel.Object,
            new ConnectionFactory());

        return new JobFactory(
            new bb.db.JobTable(jobs),
            new bb.db.JobResultTable(results.Object),
            new bb.db.JobErrorTable(errors.Object),
            new bb.db.TaskTable(tasks.Object),
            new bb.db.TaskStepTable(steps.Object),
            new JobManagement(rabbit));
    }

    private static Mock<IMongoCollection<T>> CreateInsertCollectionMock<T>(List<T> inserts)
    {
        var collection = new Mock<IMongoCollection<T>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<T>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<T, InsertOneOptions, CancellationToken>((item, _, _) => inserts.Add(item));
        return collection;
    }
}
