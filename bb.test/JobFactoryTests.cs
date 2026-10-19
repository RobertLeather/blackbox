using bb.api;
using bb.domain;
using bb.queue;
using MongoDB.Driver;
using Moq;
using RabbitMQ.Client;
using TaskModel = bb.domain.Task;

namespace bb.test;

[TestClass]
public sealed class JobFactoryTests
{
    [TestMethod]
    public void Create_copies_task_steps_into_job_steps_with_title_and_env_overrides()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var stepId = Guid.NewGuid();
        var task = new TaskModel
        {
            TaskId = taskId,
            Title = "Test a WordPress site",
            Description = "Common WordPress screening",
            Version = "1.0.0",
        };
        var step = new TaskStep
        {
            TaskStepId = stepId,
            TaskId = taskId,
            StepNumber = 1,
            Title = "Plugin enumeration",
            Description = "List installed plugins",
            Command = "wpscan --url \"$TARGET\" --enumerate p",
            EnvironmentVariables =
            [
                new EnvironmentVariable { Name = "TARGET", Value = "https://example.test" },
            ],
        };

        Job? created = null;
        var jobs = new RecordedMongoCollection<Job>([]);
        jobs.Mock
            .Setup(c => c.InsertOne(It.IsAny<Job>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<Job, InsertOneOptions, CancellationToken>((item, _, _) => created = item);

        var factory = CreateJobFactory(task, step, jobs.Object, _ => { });

        var job = factory.Create(new CreateJobRequest
        {
            TaskId = taskId,
            UserId = userId,
            Name = "wp-run-1",
            Steps =
            [
                new CreateJobStepRequest
                {
                    TaskStepId = stepId,
                    EnvironmentVariables =
                    [
                        new EnvironmentVariable { Name = "TARGET", Value = "https://victim.test" },
                    ],
                },
            ],
        });

        Assert.AreEqual("wp-run-1", job.Name);
        Assert.AreEqual(taskId, job.TaskId);
        Assert.AreEqual(userId, job.UserId);
        Assert.AreEqual(JobStatus.Queued, job.Status);
        Assert.AreEqual(1, job.Steps.Count);

        var jobStep = job.Steps[0];
        Assert.AreEqual(stepId, jobStep.TaskStepId);
        Assert.AreEqual(1, jobStep.StepNumber);
        Assert.AreEqual("Plugin enumeration", jobStep.Title);
        Assert.AreEqual("List installed plugins", jobStep.Description);
        Assert.AreEqual("wpscan --url \"$TARGET\" --enumerate p", jobStep.Command);
        Assert.AreEqual(OnFailureEnum.Stop, jobStep.OnFailureAction);
        Assert.AreEqual((short)0, jobStep.RequeueCount);
        Assert.AreEqual(1, jobStep.EnvironmentVariables.Count);
        Assert.AreEqual("TARGET", jobStep.EnvironmentVariables[0].Name);
        Assert.AreEqual("https://victim.test", jobStep.EnvironmentVariables[0].Value);

        Assert.IsNotNull(created);
        Assert.AreEqual(job.Id, created!.Id);
    }

    [TestMethod]
    public void GetStepTemplates_omits_command_and_returns_env_defaults()
    {
        var taskId = Guid.NewGuid();
        var stepId = Guid.NewGuid();
        var task = new TaskModel { TaskId = taskId, Title = "Test a WordPress site" };
        var step = new TaskStep
        {
            TaskStepId = stepId,
            TaskId = taskId,
            StepNumber = 2,
            Title = "Weak credential check",
            Description = "Try common logins",
            Command = "SECRET_COMMAND_MUST_NOT_LEAK",
            EnvironmentVariables =
            [
                new EnvironmentVariable { Name = "USER", Value = "admin" },
            ],
        };

        var factory = CreateJobFactory(task, step, new RecordedMongoCollection<Job>([]).Object, _ => { });
        var templates = factory.GetStepTemplates(taskId);

        Assert.AreEqual(1, templates.Count);
        var template = templates[0];
        Assert.AreEqual(stepId, template.TaskStepId);
        Assert.AreEqual(taskId, template.TaskId);
        Assert.AreEqual(2, template.StepNumber);
        Assert.AreEqual("Weak credential check", template.Title);
        Assert.AreEqual("Try common logins", template.Description);
        Assert.AreEqual(OnFailureEnum.Stop, template.OnFailureAction);
        Assert.AreEqual((short)0, template.RequeueCount);
        Assert.AreEqual("admin", template.EnvironmentVariables.Single(v => v.Name == "USER").Value);

        var templateType = typeof(JobStepTemplate);
        Assert.IsNull(templateType.GetProperty("Command"));
        Assert.IsNotNull(templateType.GetProperty(nameof(JobStepTemplate.OnFailureAction)));
        Assert.IsNotNull(templateType.GetProperty(nameof(JobStepTemplate.RequeueCount)));
        Assert.IsFalse(System.Text.Json.JsonSerializer.Serialize(template).Contains("SECRET_COMMAND_MUST_NOT_LEAK", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Create_copies_on_failure_action_and_requeue_count()
    {
        var taskId = Guid.NewGuid();
        var stepId = Guid.NewGuid();
        var task = new TaskModel { TaskId = taskId, Title = "Retryable scan" };
        var step = new TaskStep
        {
            TaskStepId = stepId,
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            Command = "nmap",
            OnFailureAction = OnFailureEnum.LimitedRequeue,
            RequeueCount = 4,
        };

        var factory = CreateJobFactory(task, step, new RecordedMongoCollection<Job>([]).Object, _ => { });
        var job = factory.Create(new CreateJobRequest
        {
            TaskId = taskId,
            UserId = Guid.NewGuid(),
        });

        Assert.AreEqual(1, job.Steps.Count);
        Assert.AreEqual(OnFailureEnum.LimitedRequeue, job.Steps[0].OnFailureAction);
        Assert.AreEqual((short)4, job.Steps[0].RequeueCount);
    }

    [TestMethod]
    public void GetStepTemplates_includes_on_failure_action_and_requeue_count()
    {
        var taskId = Guid.NewGuid();
        var stepId = Guid.NewGuid();
        var task = new TaskModel { TaskId = taskId, Title = "Retryable scan" };
        var step = new TaskStep
        {
            TaskStepId = stepId,
            TaskId = taskId,
            StepNumber = 1,
            Title = "Probe",
            Command = "SECRET_COMMAND_MUST_NOT_LEAK",
            OnFailureAction = OnFailureEnum.UnlimitedRequeueUntilManualStop,
            RequeueCount = 0,
        };

        var factory = CreateJobFactory(task, step, new RecordedMongoCollection<Job>([]).Object, _ => { });
        var template = factory.GetStepTemplates(taskId).Single();

        Assert.AreEqual(OnFailureEnum.UnlimitedRequeueUntilManualStop, template.OnFailureAction);
        Assert.AreEqual((short)0, template.RequeueCount);
        Assert.IsFalse(System.Text.Json.JsonSerializer.Serialize(template).Contains("SECRET_COMMAND_MUST_NOT_LEAK", StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetStepTemplates_returns_empty_for_unknown_task()
    {
        var factory = CreateJobFactory(
            new TaskModel { TaskId = Guid.NewGuid(), Title = "other" },
            new TaskStep
            {
                TaskStepId = Guid.NewGuid(),
                TaskId = Guid.NewGuid(),
                StepNumber = 1,
                Title = "x",
                Command = "echo",
            },
            new RecordedMongoCollection<Job>([]).Object,
            _ => { });

        var templates = factory.GetStepTemplates(Guid.NewGuid());
        Assert.AreEqual(0, templates.Count);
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
