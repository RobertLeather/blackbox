using MongoDB.Driver;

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
}
