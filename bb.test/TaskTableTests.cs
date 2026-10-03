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
        var task = new bb.domain.Task { TaskId = taskId, Title = "Found Task" };
        var collection = new RecordedMongoCollection<bb.domain.Task>([task]);
        var table = new bb.db.TaskTable(collection.Object);

        var result = table.GetById(taskId);

        Assert.IsNotNull(result);
        Assert.AreEqual(taskId, result.TaskId);
        Assert.AreEqual("Found Task", result.Title);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.Task>.AssertPredicate(
            collection.Filter,
            task,
            new() { TaskId = Guid.NewGuid(), Title = "Other" });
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
        var task = new bb.domain.Task { TaskId = Guid.Empty, Title = "New Task" };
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
