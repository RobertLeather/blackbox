using bb.api;
using bb.domain;
using MongoDB.Driver;
using Moq;
using TaskModel = bb.domain.Task;

namespace bb.test;

[TestClass]
public sealed class ScheduleTriggerFactoryTests
{
    [TestMethod]
    public void Create_sets_next_run_for_future_one_shot()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var scheduledAt = DateTime.UtcNow.AddHours(3);
        var (factory, inserted) = CreateFactory(taskId, userId);

        var created = factory.Create(new ScheduleTrigger
        {
            Id = Guid.Empty,
            Name = " tomorrow ",
            TaskId = taskId,
            UserId = userId,
            Recurrence = ScheduleRecurrence.Once,
            ScheduledAt = scheduledAt,
            IsEnabled = true,
        });

        Assert.AreEqual("tomorrow", created.Name);
        Assert.AreEqual(DateTime.SpecifyKind(scheduledAt, DateTimeKind.Utc), created.NextRunAt);
        Assert.IsNotNull(inserted.Value);
        Assert.AreEqual(created.Id, inserted.Value!.Id);
    }

    [TestMethod]
    public void Create_rejects_past_one_shot()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var (factory, _) = CreateFactory(taskId, userId);

        var ex = Assert.Throws<InvalidOperationException>(() => factory.Create(new ScheduleTrigger
        {
            Id = Guid.Empty,
            Name = "late",
            TaskId = taskId,
            UserId = userId,
            Recurrence = ScheduleRecurrence.Once,
            ScheduledAt = DateTime.UtcNow.AddMinutes(-5),
            IsEnabled = true,
        }));

        StringAssert.Contains(ex.Message, "future");
    }

    [TestMethod]
    public void Create_rejects_unknown_task()
    {
        var userId = Guid.NewGuid();
        // Empty task collection so GetById returns null (RecordedMongoCollection does not evaluate filters).
        var (factory, _) = CreateFactory(taskId: null, userId);

        var ex = Assert.Throws<InvalidOperationException>(() => factory.Create(new ScheduleTrigger
        {
            Id = Guid.Empty,
            Name = "missing-task",
            TaskId = Guid.NewGuid(),
            UserId = userId,
            Recurrence = ScheduleRecurrence.Daily,
            ScheduledAt = DateTime.UtcNow.AddHours(1),
            IsEnabled = true,
        }));

        StringAssert.Contains(ex.Message, "Task");
    }

    [TestMethod]
    public void Create_rejects_weekly_without_days()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var (factory, _) = CreateFactory(taskId, userId);

        var ex = Assert.Throws<InvalidOperationException>(() => factory.Create(new ScheduleTrigger
        {
            Id = Guid.Empty,
            Name = "weekly",
            TaskId = taskId,
            UserId = userId,
            Recurrence = ScheduleRecurrence.Weekly,
            ScheduledAt = DateTime.UtcNow.AddHours(1),
            DaysOfWeek = ScheduleDays.None,
            IsEnabled = true,
        }));

        StringAssert.Contains(ex.Message, "day of week");
    }

    private static (ScheduleTriggerFactory Factory, StrongBox<ScheduleTrigger?> Inserted) CreateFactory(
        Guid? taskId,
        Guid userId)
    {
        var inserted = new StrongBox<ScheduleTrigger?>();
        var triggerCollection = new Mock<IMongoCollection<ScheduleTrigger>>();
        triggerCollection
            .Setup(c => c.InsertOne(It.IsAny<ScheduleTrigger>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<ScheduleTrigger, InsertOneOptions, CancellationToken>((item, _, _) => inserted.Value = item);

        var taskDocs = taskId is Guid id
            ? new List<TaskModel> { new() { TaskId = id, Title = "Smoke" } }
            : [];
        var tasks = new RecordedMongoCollection<TaskModel>(taskDocs);
        var users = new RecordedMongoCollection<User>(
        [
            new User
            {
                Id = userId,
                FirstName = "Alice",
                LastName = "Johnson",
                Email = "alice@example.com",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            },
        ]);

        var factory = new ScheduleTriggerFactory(
            new bb.db.ScheduleTriggerTable(triggerCollection.Object),
            new bb.db.TaskTable(tasks.Object),
            new bb.db.UserTable(users.Object));

        return (factory, inserted);
    }

    private sealed class StrongBox<T>
    {
        public T Value { get; set; } = default!;
    }
}
