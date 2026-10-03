using bb.domain;
using MongoDB.Driver;
using Moq;

namespace bb.test;

[TestClass]
public sealed class ScheduleTriggerTableTests
{
    [TestMethod]
    public void GetAll_returns_triggers()
    {
        var triggers = new List<ScheduleTrigger>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "nightly",
                TaskId = Guid.NewGuid(),
                UserId = Guid.NewGuid(),
                ScheduledAt = DateTime.UtcNow.AddHours(1),
            },
        };
        var collection = new RecordedMongoCollection<ScheduleTrigger>(triggers);
        var table = new bb.db.ScheduleTriggerTable(collection.Object);

        var result = table.GetAll();

        Assert.HasCount(1, result);
        Assert.AreEqual("nightly", result[0].Name);
    }

    [TestMethod]
    public void Create_assigns_id_and_created_at()
    {
        var trigger = new ScheduleTrigger
        {
            Id = Guid.Empty,
            Name = "once",
            TaskId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            ScheduledAt = DateTime.UtcNow.AddDays(1),
        };
        ScheduleTrigger? inserted = null;
        var collection = new Mock<IMongoCollection<ScheduleTrigger>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<ScheduleTrigger>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<ScheduleTrigger, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        new bb.db.ScheduleTriggerTable(collection.Object).Create(trigger);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.Id);
        Assert.AreNotEqual(default, inserted.CreatedAt);
    }

    [TestMethod]
    public void GetDue_filters_enabled_triggers_at_or_before_now()
    {
        var now = new DateTime(2026, 4, 1, 12, 0, 0, DateTimeKind.Utc);
        var due = new ScheduleTrigger
        {
            Id = Guid.NewGuid(),
            Name = "due",
            TaskId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            ScheduledAt = now.AddMinutes(-5),
            IsEnabled = true,
            NextRunAt = now.AddMinutes(-1),
        };
        var future = new ScheduleTrigger
        {
            Id = Guid.NewGuid(),
            Name = "future",
            TaskId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            ScheduledAt = now.AddHours(2),
            IsEnabled = true,
            NextRunAt = now.AddHours(2),
        };
        var collection = new RecordedMongoCollection<ScheduleTrigger>([due, future]);
        var table = new bb.db.ScheduleTriggerTable(collection.Object);

        _ = table.GetDue(now);

        RecordedMongoCollection<ScheduleTrigger>.AssertPredicate(collection.Filter, due, future);
    }
}
