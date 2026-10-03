using bb.agent;
using bb.domain;
using bb.queue;
using MongoDB.Driver;
using Moq;
using RabbitMQ.Client;

namespace bb.test;

[TestClass]
public sealed class JobProcessorTests
{
    [TestMethod]
    public void ProcessJob_executes_steps_and_publishes_result()
    {
        var taskStepId = Guid.NewGuid();
        var jobStepId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var taskStep = new TaskStep
        {
            TaskStepId = taskStepId,
            TaskId = Guid.NewGuid(),
            StepNumber = 1,
            Title = "echo",
            Command = "echo hi",
        };
        var job = new Job
        {
            Id = jobId,
            Name = "processor-job",
            CreatedAt = DateTime.UtcNow,
            TaskId = taskStep.TaskId,
            UserId = Guid.NewGuid(),
            Status = JobStatus.Queued,
            Steps =
            [
                new JobStep
                {
                    Id = jobStepId,
                    JobId = jobId,
                    StepNumber = 1,
                    TaskStepId = taskStepId,
                    EnvironmentVariables = [new EnvironmentVariable { Name = "A", Value = "1" }],
                },
            ],
        };

        var taskSteps = new RecordedMongoCollection<TaskStep>([taskStep]);
        var jobs = CreateJobCollectionMock();
        var resultInserts = new List<JobResult>();
        var results = CreateInsertCollectionMock(resultInserts);
        var errorInserts = new List<JobError>();
        var errors = CreateInsertCollectionMock(errorInserts);
        var crashInserts = new List<CrashReport>();
        var crashes = CreateInsertCollectionMock(crashInserts);

        byte[]? publishedBody = null;
        var properties = CreatePropertiesMock();
        var channel = CreateOpenChannelMock();
        channel.Setup(c => c.QueueDeclarePassive(ResultManagement.ResultQueueName))
            .Returns(new QueueDeclareOk(ResultManagement.ResultQueueName, 0, 0));
        channel.Setup(c => c.CreateBasicProperties()).Returns(properties.Object);
        channel.Setup(c => c.BasicPublish(
                string.Empty,
                ResultManagement.ResultQueueName,
                false,
                It.IsAny<IBasicProperties>(),
                It.IsAny<ReadOnlyMemory<byte>>()))
            .Callback<string, string, bool, IBasicProperties, ReadOnlyMemory<byte>>(
                (_, _, _, _, body) => publishedBody = body.ToArray());

        var rabbit = new RabbitMqManager(
            new Mock<IConnection>().Object,
            channel.Object,
            new ConnectionFactory());

        var executor = new Mock<ICommandExecutor>();
        executor.Setup(e => e.Execute("echo hi", It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns(new CommandExecutionResult { ExitCode = 0, Stdout = "hi\n", Stderr = string.Empty });

        var processor = new JobProcessor(
            new bb.db.TaskStepTable(taskSteps.Object),
            new bb.db.JobTable(jobs.Object),
            new bb.db.JobResultTable(results.Object),
            new bb.db.JobErrorTable(errors.Object),
            new bb.db.CrashReportTable(crashes.Object),
            new ResultManagement(rabbit),
            new ErrorManagement(rabbit),
            executor.Object);

        processor.ProcessJob(job);

        Assert.HasCount(1, resultInserts);
        Assert.AreEqual(JobStatus.Succeeded, resultInserts[0].Status);
        Assert.IsEmpty(errorInserts);
        Assert.IsEmpty(crashInserts);
        Assert.IsNotNull(publishedBody);
        executor.Verify(
            e => e.Execute("echo hi", It.Is<IReadOnlyDictionary<string, string>>(env => env["A"] == "1")),
            Times.Once);
    }

    [TestMethod]
    public void ProcessJob_publishes_error_when_command_fails()
    {
        var taskStepId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var taskStep = new TaskStep
        {
            TaskStepId = taskStepId,
            TaskId = Guid.NewGuid(),
            StepNumber = 1,
            Title = "fail",
            Command = "false",
        };
        var job = new Job
        {
            Id = jobId,
            Name = "failing-job",
            CreatedAt = DateTime.UtcNow,
            TaskId = taskStep.TaskId,
            UserId = Guid.NewGuid(),
            Status = JobStatus.Queued,
            Steps =
            [
                new JobStep
                {
                    Id = Guid.NewGuid(),
                    JobId = jobId,
                    StepNumber = 1,
                    TaskStepId = taskStepId,
                },
            ],
        };

        var taskSteps = new RecordedMongoCollection<TaskStep>([taskStep]);
        var jobs = CreateJobCollectionMock();
        var resultInserts = new List<JobResult>();
        var results = CreateInsertCollectionMock(resultInserts);
        var errorInserts = new List<JobError>();
        var errors = CreateInsertCollectionMock(errorInserts);
        var crashInserts = new List<CrashReport>();
        var crashes = CreateInsertCollectionMock(crashInserts);

        var properties = CreatePropertiesMock();
        var channel = CreateOpenChannelMock();
        channel.Setup(c => c.QueueDeclarePassive(ErrorManagement.ErrorQueueName))
            .Returns(new QueueDeclareOk(ErrorManagement.ErrorQueueName, 0, 0));
        channel.Setup(c => c.CreateBasicProperties()).Returns(properties.Object);
        channel.Setup(c => c.BasicPublish(
                string.Empty,
                ErrorManagement.ErrorQueueName,
                false,
                It.IsAny<IBasicProperties>(),
                It.IsAny<ReadOnlyMemory<byte>>()));

        var rabbit = new RabbitMqManager(
            new Mock<IConnection>().Object,
            channel.Object,
            new ConnectionFactory());

        var executor = new Mock<ICommandExecutor>();
        executor.Setup(e => e.Execute("false", It.IsAny<IReadOnlyDictionary<string, string>>()))
            .Returns(new CommandExecutionResult { ExitCode = 1, Stdout = string.Empty, Stderr = "nope" });

        var processor = new JobProcessor(
            new bb.db.TaskStepTable(taskSteps.Object),
            new bb.db.JobTable(jobs.Object),
            new bb.db.JobResultTable(results.Object),
            new bb.db.JobErrorTable(errors.Object),
            new bb.db.CrashReportTable(crashes.Object),
            new ResultManagement(rabbit),
            new ErrorManagement(rabbit),
            executor.Object,
            agentHost: "test-agent");

        var ex = Assert.ThrowsExactly<InvalidOperationException>(() => processor.ProcessJob(job));

        Assert.Contains("exited with code 1", ex.Message);
        Assert.IsEmpty(resultInserts);
        Assert.HasCount(1, errorInserts);
        Assert.AreEqual(jobId, errorInserts[0].JobId);
        Assert.HasCount(1, crashInserts);
        Assert.AreEqual(jobId, crashInserts[0].JobId);
        Assert.AreEqual("agent", crashInserts[0].Source);
        Assert.AreEqual("test-agent", crashInserts[0].AgentHost);
    }

    [TestMethod]
    public void BuildCommand_exports_environment_variables()
    {
        var command = SshCommandExecutor.BuildCommand(
            "echo $GREETING",
            new Dictionary<string, string> { ["GREETING"] = "hi" });

        Assert.AreEqual("export 'GREETING'='hi'; echo $GREETING", command);
    }

    private static Mock<IMongoCollection<Job>> CreateJobCollectionMock()
    {
        var collection = new Mock<IMongoCollection<Job>>();
        collection
            .Setup(c => c.UpdateOne(
                It.IsAny<FilterDefinition<Job>>(),
                It.IsAny<UpdateDefinition<Job>>(),
                It.IsAny<UpdateOptions>(),
                It.IsAny<CancellationToken>()))
            .Returns(new UpdateResult.Acknowledged(1, 1, null));
        return collection;
    }

    private static Mock<IMongoCollection<T>> CreateInsertCollectionMock<T>(List<T> inserted)
    {
        var collection = new Mock<IMongoCollection<T>>();
        collection
            .Setup(c => c.InsertOne(It.IsAny<T>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()))
            .Callback<T, InsertOneOptions, CancellationToken>((item, _, _) => inserted.Add(item));
        return collection;
    }

    private static Mock<IModel> CreateOpenChannelMock()
    {
        var channel = new Mock<IModel>();
        channel.SetupGet(c => c.IsOpen).Returns(true);
        return channel;
    }

    private static Mock<IBasicProperties> CreatePropertiesMock()
    {
        var properties = new Mock<IBasicProperties>();
        properties.SetupProperty(p => p.Persistent);
        properties.SetupProperty(p => p.ContentType);
        properties.SetupProperty(p => p.ContentEncoding);
        properties.SetupProperty(p => p.Headers);
        return properties;
    }
}
