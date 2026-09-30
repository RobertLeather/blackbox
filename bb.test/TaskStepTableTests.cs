using MongoDB.Driver;

namespace bb.test;

[TestClass]
public sealed class TaskStepTableTests
{
    [TestMethod]
    public void GetAll_returns_empty_list_when_collection_is_empty()
    {
        var collection = new RecordedMongoCollection<bb.domain.TaskStep>([]);
        var table = new bb.db.TaskStepTable(collection.Object);

        var result = table.GetAll();

        Assert.IsNotNull(result);
        Assert.IsEmpty(result);
        Assert.AreSame(Builders<bb.domain.TaskStep>.Filter.Empty, collection.Filter);
        Assert.IsNull(collection.Options?.Limit);
    }

    [TestMethod]
    public void GetAll_returns_all_items_when_collection_has_items()
    {
        var steps = new List<bb.domain.TaskStep>
        {
            new() { TaskStepId = Guid.NewGuid(), TaskId = Guid.NewGuid(), StepNumber = 1, Title = "Step 1" },
            new() { TaskStepId = Guid.NewGuid(), TaskId = Guid.NewGuid(), StepNumber = 2, Title = "Step 2" },
        };
        var collection = new RecordedMongoCollection<bb.domain.TaskStep>(steps);
        var table = new bb.db.TaskStepTable(collection.Object);

        var result = table.GetAll();

        Assert.IsNotNull(result);
        Assert.HasCount(2, result);
        CollectionAssert.AreEqual(steps, result.ToList());
        Assert.AreSame(Builders<bb.domain.TaskStep>.Filter.Empty, collection.Filter);
        Assert.IsNull(collection.Options?.Limit);
    }

    [TestMethod]
    public void GetById_returns_task_step_when_found()
    {
        var taskStepId = Guid.NewGuid();
        var step = new bb.domain.TaskStep
        {
            TaskStepId = taskStepId,
            TaskId = Guid.NewGuid(),
            StepNumber = 1,
            Title = "Found Step"
        };
        var collection = new RecordedMongoCollection<bb.domain.TaskStep>([step]);
        var table = new bb.db.TaskStepTable(collection.Object);

        var result = table.GetById(taskStepId);

        Assert.IsNotNull(result);
        Assert.AreEqual(taskStepId, result.TaskStepId);
        Assert.AreEqual("Found Step", result.Title);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.TaskStep>.AssertPredicate(
            collection.Filter,
            step,
            new() { TaskStepId = Guid.NewGuid(), TaskId = Guid.NewGuid(), StepNumber = 2, Title = "Other" });
    }

    [TestMethod]
    public void GetById_returns_null_when_not_found()
    {
        var taskStepId = Guid.NewGuid();
        var collection = new RecordedMongoCollection<bb.domain.TaskStep>([]);
        var table = new bb.db.TaskStepTable(collection.Object);

        var result = table.GetById(taskStepId);

        Assert.IsNull(result);
        Assert.AreEqual(1, collection.Options?.Limit);
        RecordedMongoCollection<bb.domain.TaskStep>.AssertPredicate(
            collection.Filter,
            new() { TaskStepId = taskStepId, TaskId = Guid.NewGuid(), StepNumber = 1, Title = "Match" },
            new() { TaskStepId = Guid.NewGuid(), TaskId = Guid.NewGuid(), StepNumber = 1, Title = "Other" });
    }
}
