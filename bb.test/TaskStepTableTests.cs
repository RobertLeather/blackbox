using MongoDB.Driver;
using Moq;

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

    [TestMethod]
    public void Create_inserts_task_step_and_assigns_id_when_empty()
    {
        var step = new bb.domain.TaskStep
        {
            TaskStepId = Guid.Empty,
            TaskId = Guid.NewGuid(),
            StepNumber = 1,
            Title = "New Step",
        };
        bb.domain.TaskStep? inserted = null;
        var collection = new Mock<IMongoCollection<bb.domain.TaskStep>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<bb.domain.TaskStep>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<bb.domain.TaskStep, InsertOneOptions, CancellationToken>((item, _, _) => inserted = item);

        var table = new bb.db.TaskStepTable(collection.Object);
        table.Create(step);

        Assert.IsNotNull(inserted);
        Assert.AreNotEqual(Guid.Empty, inserted.TaskStepId);
        Assert.AreEqual("New Step", inserted.Title);
    }

    [TestMethod]
    public void Update_replaces_task_step_with_route_id()
    {
        var id = Guid.NewGuid();
        var step = new bb.domain.TaskStep
        {
            TaskStepId = Guid.NewGuid(),
            TaskId = Guid.NewGuid(),
            StepNumber = 2,
            Title = "Updated",
        };
        bb.domain.TaskStep? replaced = null;
        FilterDefinition<bb.domain.TaskStep>? filter = null;

        var collection = new Mock<IMongoCollection<bb.domain.TaskStep>>();
        collection
            .Setup(c => c.ReplaceOne(
                It.IsAny<FilterDefinition<bb.domain.TaskStep>>(),
                It.IsAny<bb.domain.TaskStep>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<bb.domain.TaskStep>, bb.domain.TaskStep, ReplaceOptions, CancellationToken>((f, item, _, _) =>
            {
                filter = f;
                replaced = item;
            });

        var table = new bb.db.TaskStepTable(collection.Object);
        table.Update(id, step);

        Assert.IsNotNull(replaced);
        Assert.AreEqual(id, replaced.TaskStepId);
        RecordedMongoCollection<bb.domain.TaskStep>.AssertPredicate(
            filter,
            new() { TaskStepId = id, TaskId = Guid.NewGuid(), StepNumber = 1, Title = "Match" },
            new() { TaskStepId = Guid.NewGuid(), TaskId = Guid.NewGuid(), StepNumber = 1, Title = "Other" });
    }

    [TestMethod]
    public void Delete_removes_task_step_by_id()
    {
        var id = Guid.NewGuid();
        FilterDefinition<bb.domain.TaskStep>? filter = null;
        var collection = new Mock<IMongoCollection<bb.domain.TaskStep>>();
        collection
            .Setup(c => c.DeleteOne(It.IsAny<FilterDefinition<bb.domain.TaskStep>>(), It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<bb.domain.TaskStep>, CancellationToken>((f, _) => filter = f);

        var table = new bb.db.TaskStepTable(collection.Object);
        table.Delete(id);

        RecordedMongoCollection<bb.domain.TaskStep>.AssertPredicate(
            filter,
            new() { TaskStepId = id, TaskId = Guid.NewGuid(), StepNumber = 1, Title = "Match" },
            new() { TaskStepId = Guid.NewGuid(), TaskId = Guid.NewGuid(), StepNumber = 1, Title = "Other" });
    }
}
