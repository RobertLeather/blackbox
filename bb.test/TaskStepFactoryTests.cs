using bb.api;
using bb.domain;
using MongoDB.Driver;
using Moq;
using TaskModel = bb.domain.Task;

namespace bb.test;

[TestClass]
public sealed class TaskStepFactoryTests
{
    [TestMethod]
    public void Create_persists_on_failure_action_and_requeue_count()
    {
        var taskId = Guid.NewGuid();
        var inserts = new List<TaskStep>();
        var factory = CreateFactory(new TaskModel { TaskId = taskId, Title = "Task" }, existing: null, inserts);

        var created = factory.Create(new TaskStep
        {
            TaskStepId = Guid.Empty,
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            Command = "nmap",
            OnFailureAction = OnFailureEnum.LimitedRequeue,
            RequeueCount = 3,
        });

        Assert.AreEqual(OnFailureEnum.LimitedRequeue, created.OnFailureAction);
        Assert.AreEqual((short)3, created.RequeueCount);
        Assert.HasCount(1, inserts);
        Assert.AreEqual(OnFailureEnum.LimitedRequeue, inserts[0].OnFailureAction);
        Assert.AreEqual((short)3, inserts[0].RequeueCount);
    }

    [TestMethod]
    public void Create_rejects_limited_requeue_without_count()
    {
        var taskId = Guid.NewGuid();
        var factory = CreateFactory(new TaskModel { TaskId = taskId, Title = "Task" }, existing: null, []);

        var ex = Assert.ThrowsExactly<InvalidOperationException>(() => factory.Create(new TaskStep
        {
            TaskStepId = Guid.NewGuid(),
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            OnFailureAction = OnFailureEnum.LimitedRequeue,
            RequeueCount = 0,
        }));

        Assert.Contains("RequeueCount", ex.Message);
    }

    [TestMethod]
    public void Create_rejects_negative_requeue_count()
    {
        var taskId = Guid.NewGuid();
        var factory = CreateFactory(new TaskModel { TaskId = taskId, Title = "Task" }, existing: null, []);

        var ex = Assert.ThrowsExactly<InvalidOperationException>(() => factory.Create(new TaskStep
        {
            TaskStepId = Guid.NewGuid(),
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            OnFailureAction = OnFailureEnum.Stop,
            RequeueCount = -1,
        }));

        Assert.Contains("negative", ex.Message);
    }

    [TestMethod]
    public void Create_rejects_undefined_on_failure_action()
    {
        var taskId = Guid.NewGuid();
        var factory = CreateFactory(new TaskModel { TaskId = taskId, Title = "Task" }, existing: null, []);

        var ex = Assert.ThrowsExactly<InvalidOperationException>(() => factory.Create(new TaskStep
        {
            TaskStepId = Guid.NewGuid(),
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            OnFailureAction = (OnFailureEnum)99,
        }));

        Assert.Contains("OnFailureAction", ex.Message);
    }

    [TestMethod]
    public void Update_persists_on_failure_action_and_requeue_count()
    {
        var taskId = Guid.NewGuid();
        var stepId = Guid.NewGuid();
        var existing = new TaskStep
        {
            TaskStepId = stepId,
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            OnFailureAction = OnFailureEnum.Stop,
        };
        TaskStep? replaced = null;
        var factory = CreateFactory(
            new TaskModel { TaskId = taskId, Title = "Task" },
            existing,
            [],
            onReplace: item => replaced = item);

        var updated = factory.Update(stepId, new TaskStep
        {
            TaskStepId = stepId,
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            OnFailureAction = OnFailureEnum.SkipStep,
            RequeueCount = 0,
        });

        Assert.IsNotNull(updated);
        Assert.AreEqual(OnFailureEnum.SkipStep, updated!.OnFailureAction);
        Assert.IsNotNull(replaced);
        Assert.AreEqual(OnFailureEnum.SkipStep, replaced!.OnFailureAction);
    }

    private static TaskStepFactory CreateFactory(
        TaskModel task,
        TaskStep? existing,
        List<TaskStep> inserts,
        Action<TaskStep>? onReplace = null)
    {
        var tasks = new RecordedMongoCollection<TaskModel>([task]);
        var steps = new RecordedMongoCollection<TaskStep>(existing is null ? [] : [existing]);
        steps.Mock
            .Setup(c => c.InsertOne(It.IsAny<TaskStep>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<TaskStep, InsertOneOptions, CancellationToken>((item, _, _) => inserts.Add(item));
        steps.Mock
            .Setup(c => c.ReplaceOne(
                It.IsAny<FilterDefinition<TaskStep>>(),
                It.IsAny<TaskStep>(),
                It.IsAny<ReplaceOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<FilterDefinition<TaskStep>, TaskStep, ReplaceOptions, CancellationToken>((_, item, _, _) =>
                onReplace?.Invoke(item));

        return new TaskStepFactory(new bb.db.TaskStepTable(steps.Object), new bb.db.TaskTable(tasks.Object));
    }
}
