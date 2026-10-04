using MongoDB.Driver;
using Moq;

namespace bb.test;

[TestClass]
public sealed class TaskTableTests
{
    [TestMethod]
    public void GetAll_returns_empty_list_when_collection_is_empty()
    {
        var collection = new RecordedMongoCollection<bb.domain.Task>([]);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetAll();

        Assert.IsNotNull(result);
        Assert.IsEmpty(result);
        Assert.AreSame(Builders<bb.domain.Task>.Filter.Empty, collection.Filter);
        Assert.IsNull(collection.Options?.Limit);
    }

    [TestMethod]
    public void GetAll_returns_all_items_when_collection_has_items()
    {
        var tasks = new List<bb.domain.Task>
        {
            new() { TaskId = Guid.NewGuid(), Title = "Task 1" },
            new() { TaskId = Guid.NewGuid(), Title = "Task 2" },
        };
        var collection = new RecordedMongoCollection<bb.domain.Task>(tasks);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetAll();

        Assert.IsNotNull(result);
        Assert.HasCount(2, result);
        CollectionAssert.AreEqual(tasks, result.ToList());
        Assert.AreSame(Builders<bb.domain.Task>.Filter.Empty, collection.Filter);
        Assert.IsNull(collection.Options?.Limit);
    }

    [TestMethod]
    public void GetById_returns_task_when_found()
    {
        var taskId = Guid.NewGuid();
        var task = new bb.domain.Task { TaskId = taskId, Title = "Found Task", Version = "1.2.3" };
        var collection = new RecordedMongoCollection<bb.domain.Task>([task]);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetById(taskId);

        Assert.IsNotNull(result);
        Assert.AreEqual(taskId, result.TaskId);
        Assert.AreEqual("Found Task", result.Title);
        Assert.AreEqual("1.2.3", result.Version);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.Task>.AssertPredicate(
            collection.Filter,
            task,
            new() { TaskId = Guid.NewGuid(), Title = "Other", Version = "1.2.3" });
    }

    [TestMethod]
    public void GetByIdAndVersion_returns_task_when_id_and_version_match()
    {
        var taskId = Guid.NewGuid();
        var task = new bb.domain.Task { TaskId = taskId, Title = "Versioned", Version = "2.0.0" };
        var collection = new RecordedMongoCollection<bb.domain.Task>([task]);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetByIdAndVersion(taskId, "2.0.0");
        var missing = table.GetByIdAndVersion(taskId, "1.0.0");

        Assert.IsNotNull(result);
        Assert.AreEqual(taskId, result.TaskId);
        Assert.AreEqual("2.0.0", result.Version);
        Assert.IsNull(missing);
    }

    [TestMethod]
    public void GetByIdAndVersion_treats_blank_stored_version_as_default()
    {
        var taskId = Guid.NewGuid();
        var task = new bb.domain.Task { TaskId = taskId, Title = "Legacy", Version = "" };
        var collection = new RecordedMongoCollection<bb.domain.Task>([task]);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetByIdAndVersion(taskId, bb.db.TaskTable.DefaultVersion);

        Assert.IsNotNull(result);
        Assert.AreEqual(bb.db.TaskTable.DefaultVersion, result.Version);
    }

    [TestMethod]
    public void GetByVersion_filters_by_version()
    {
        var match = new bb.domain.Task { TaskId = Guid.NewGuid(), Title = "A", Version = "1.0.0" };
        var other = new bb.domain.Task { TaskId = Guid.NewGuid(), Title = "B", Version = "2.0.0" };
        // Seed only the match: RecordedMongoCollection returns all seeded docs for Find.ToList.
        var collection = new RecordedMongoCollection<bb.domain.Task>([match]);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetByVersion("1.0.0");
        var none = table.GetByVersion("9.9.9");

        Assert.HasCount(1, result);
        Assert.AreEqual("A", result[0].Title);
        Assert.IsEmpty(none);

        // In-memory filter also excludes non-matching versions when both are present.
        var both = new RecordedMongoCollection<bb.domain.Task>([match, other]);
        var filtered = new bb.db.TaskTable(both.Object).GetByVersion("1.0.0");
        Assert.HasCount(1, filtered);
        Assert.AreEqual(match.TaskId, filtered[0].TaskId);
    }

    [TestMethod]
    public void GetById_returns_null_when_not_found()
    {
        var taskId = Guid.NewGuid();
        var collection = new RecordedMongoCollection<bb.domain.Task>([]);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetById(taskId);

        Assert.IsNull(result);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.Task>.AssertPredicate(
            collection.Filter,
            new() { TaskId = taskId, Title = "Match" },
            new() { TaskId = Guid.NewGuid(), Title = "Other" });
    }

    [TestMethod]
    public void Create_inserts_task_and_assigns_id_when_empty()
    {
        var task = new bb.domain.Task { TaskId = Guid.Empty, Title = "New Task", Version = "" };
        bb.domain.Task? inserted = null;
        var collection = new Mock<IMongoCollection<bb.domain.Task>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<bb.domain.Task>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<bb.domain.Task, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        var table = new bb.db.TaskTable(collection.Object);
        table.Create(task);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.TaskId);
        Assert.AreEqual("New Task", inserted.Title);
        Assert.AreEqual(bb.db.TaskTable.DefaultVersion, inserted.Version);
    }

    [TestMethod]
    public void Update_replaces_task_with_route_id()
    {
        var id = Guid.NewGuid();
        var task = new bb.domain.Task { TaskId = Guid.NewGuid(), Title = "Updated" };
        bb.domain.Task? replaced = null;
        FilterDefinition<bb.domain.Task>? filter = null;

        var collection = new Mock<IMongoCollection<bb.domain.Task>>();
        collection
            .Setup(c => c.ReplaceOne(
                It.IsAny<FilterDefinition<bb.domain.Task>>(),
                It.IsAny<bb.domain.Task>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<bb.domain.Task>, bb.domain.Task, ReplaceOptions, CancellationToken>((f, item, _, _) =>
            {
                filter = f;
                replaced = item;
            });

        var table = new bb.db.TaskTable(collection.Object);
        table.Update(id, task);

        Assert.IsNotNull(replaced);
        Assert.AreEqual(id, replaced.TaskId);
        RecordedMongoCollection<bb.domain.Task>.AssertPredicate(
            filter,
            new() { TaskId = id, Title = "Match" },
            new() { TaskId = Guid.NewGuid(), Title = "Other" });
    }

    [TestMethod]
    public void Delete_removes_task_by_id()
    {
        var id = Guid.NewGuid();
        FilterDefinition<bb.domain.Task>? filter = null;
        var collection = new Mock<IMongoCollection<bb.domain.Task>>();
        collection
            .Setup(c => c.DeleteOne(It.IsAny<FilterDefinition<bb.domain.Task>>(), It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<bb.domain.Task>, CancellationToken>((f, _) => filter = f);

        var table = new bb.db.TaskTable(collection.Object);
        table.Delete(id);

        RecordedMongoCollection<bb.domain.Task>.AssertPredicate(
            filter,
            new() { TaskId = id, Title = "Match" },
            new() { TaskId = Guid.NewGuid(), Title = "Other" });
    }
}
