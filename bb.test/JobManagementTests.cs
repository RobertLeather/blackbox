using System.Text;
using System.Text.Json;
using bb.domain;
using bb.queue;
using Moq;
using RabbitMQ.Client;

namespace bb.test;

[TestClass]
public sealed class JobManagementTests
{
    [TestMethod]
    public void AddJob_publishes_persistent_message_to_job_queue()
    {
        var job = CreateJob("publish-me");
        byte[]? publishedBody = null;
        IBasicProperties? publishedProperties = null;

        var properties = CreatePropertiesMock();
        var channel = CreateOpenChannelMock();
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
                (_, _, _, props, body) =>
                {
                    publishedProperties = props;
                    publishedBody = body.ToArray();
                });

        var manager = CreateManager(channel.Object);
        var jobs = new JobManagement(manager);

        jobs.AddJob(job);

        Assert.IsNotNull(publishedBody);
        Assert.IsNotNull(publishedProperties);
        Assert.IsTrue(publishedProperties.Persistent);
        Assert.AreEqual(JobMessageCodec.ContentTypeJson, publishedProperties.ContentType);
        Assert.IsNull(publishedProperties.ContentEncoding);
        Assert.IsNotNull(publishedProperties.Headers);
        Assert.IsTrue((bool)publishedProperties.Headers[JobMessageCodec.HeaderEncrypted]);
        Assert.IsFalse(publishedProperties.Headers.ContainsKey(JobMessageCodec.HeaderZstdLevel));

        var decoded = new JobMessageCodec().Decode(
            publishedBody,
            publishedProperties.ContentEncoding,
            zstdLevel: null,
            encrypted: true);
        AssertJobsEqual(job, decoded);
    }

    [TestMethod]
    public void AddJob_publishes_compressed_body_with_zstd_headers()
    {
        var job = CreateJob(new string('y', 4000));
        IBasicProperties? publishedProperties = null;
        byte[]? publishedBody = null;

        var properties = CreatePropertiesMock();
        var channel = CreateOpenChannelMock();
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
                (_, _, _, props, body) =>
                {
                    publishedProperties = props;
                    publishedBody = body.ToArray();
                });

        var jobs = new JobManagement(CreateManager(channel.Object));
        jobs.AddJob(job);

        Assert.IsNotNull(publishedProperties);
        Assert.AreEqual(JobMessageCodec.ContentEncodingZstd, publishedProperties.ContentEncoding);
        Assert.AreEqual(1, Convert.ToInt32(publishedProperties.Headers![JobMessageCodec.HeaderZstdLevel]));
        Assert.IsNotNull(publishedBody);
        Assert.IsFalse(Encoding.UTF8.GetString(publishedBody).Contains(job.Name, StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetNextJob_returns_null_when_queue_is_empty()
    {
        var channel = CreateOpenChannelMock();
        channel.Setup(c => c.QueueDeclarePassive(JobManagement.JobQueueName))
            .Returns(new QueueDeclareOk(JobManagement.JobQueueName, 0, 0));
        channel.Setup(c => c.BasicGet(JobManagement.JobQueueName, false))
            .Returns<string, bool>((_, _) => null!);

        var jobs = new JobManagement(CreateManager(channel.Object));

        Assert.IsNull(jobs.GetNextJob());
    }

    [TestMethod]
    public void GetNextJob_decodes_message_body_to_job()
    {
        var job = CreateJob("from-queue");
        var codec = new JobMessageCodec();
        var encoded = codec.Encode(job);

        var properties = CreatePropertiesMock();
        properties.Object.ContentType = encoded.ContentType;
        properties.Object.ContentEncoding = encoded.ContentEncoding;
        properties.Object.Headers = new Dictionary<string, object>
        {
            [JobMessageCodec.HeaderEncrypted] = encoded.Encrypted,
        };

        var channel = CreateOpenChannelMock();
        channel.Setup(c => c.QueueDeclarePassive(JobManagement.JobQueueName))
            .Returns(new QueueDeclareOk(JobManagement.JobQueueName, 1, 0));
        channel.Setup(c => c.BasicGet(JobManagement.JobQueueName, false))
            .Returns(new BasicGetResult(
                deliveryTag: 42,
                redelivered: false,
                exchange: string.Empty,
                routingKey: JobManagement.JobQueueName,
                messageCount: 0,
                basicProperties: properties.Object,
                body: encoded.Body));

        var jobs = new JobManagement(CreateManager(channel.Object));
        var delivery = jobs.GetNextJob();

        Assert.IsNotNull(delivery);
        Assert.AreEqual(42ul, delivery.DeliveryTag);
        AssertJobsEqual(job, delivery.Job);
    }

    [TestMethod]
    public void GetNextJob_decodes_compressed_message()
    {
        var job = CreateJob(new string('z', 4000));
        var codec = new JobMessageCodec();
        var encoded = codec.Encode(job);
        Assert.IsNotNull(encoded.ZstdLevel);

        var properties = CreatePropertiesMock();
        properties.Object.ContentType = encoded.ContentType;
        properties.Object.ContentEncoding = encoded.ContentEncoding;
        properties.Object.Headers = new Dictionary<string, object>
        {
            [JobMessageCodec.HeaderEncrypted] = encoded.Encrypted,
            [JobMessageCodec.HeaderZstdLevel] = encoded.ZstdLevel!.Value,
        };

        var channel = CreateOpenChannelMock();
        channel.Setup(c => c.QueueDeclarePassive(JobManagement.JobQueueName))
            .Returns(new QueueDeclareOk(JobManagement.JobQueueName, 1, 0));
        channel.Setup(c => c.BasicGet(JobManagement.JobQueueName, false))
            .Returns(new BasicGetResult(
                7,
                false,
                string.Empty,
                JobManagement.JobQueueName,
                0,
                properties.Object,
                encoded.Body));

        var delivery = new JobManagement(CreateManager(channel.Object)).GetNextJob();

        Assert.IsNotNull(delivery);
        AssertJobsEqual(job, delivery.Job);
    }

    [TestMethod]
    public void Acknowledge_acks_delivery_tag()
    {
        var channel = CreateOpenChannelMock();
        var jobs = new JobManagement(CreateManager(channel.Object));
        var delivery = new JobDelivery { Job = CreateJob("ack"), DeliveryTag = 99 };

        jobs.Acknowledge(delivery);

        channel.Verify(c => c.BasicAck(99ul, false), Times.Once);
    }

    [TestMethod]
    public void Reject_nacks_delivery_tag_without_requeue_by_default()
    {
        var channel = CreateOpenChannelMock();
        var jobs = new JobManagement(CreateManager(channel.Object));
        var delivery = new JobDelivery { Job = CreateJob("reject"), DeliveryTag = 11 };

        jobs.Reject(delivery);

        channel.Verify(c => c.BasicNack(11ul, false, false), Times.Once);
    }

    [TestMethod]
    public void Reject_can_requeue()
    {
        var channel = CreateOpenChannelMock();
        var jobs = new JobManagement(CreateManager(channel.Object));
        var delivery = new JobDelivery { Job = CreateJob("requeue"), DeliveryTag = 12 };

        jobs.Reject(delivery, requeue: true);

        channel.Verify(c => c.BasicNack(12ul, false, true), Times.Once);
    }

    [TestMethod]
    public void GetPendingJobCount_returns_ready_message_count()
    {
        var channel = CreateOpenChannelMock();
        channel.Setup(c => c.QueueDeclarePassive(JobManagement.JobQueueName))
            .Returns(new QueueDeclareOk(JobManagement.JobQueueName, 5, 2));

        var count = new JobManagement(CreateManager(channel.Object)).GetPendingJobCount();

        Assert.AreEqual(5u, count);
    }

    [TestMethod]
    public void PurgeJobs_purges_job_queue()
    {
        var channel = CreateOpenChannelMock();
        channel.Setup(c => c.QueuePurge(JobManagement.JobQueueName)).Returns(3u);

        var purged = new JobManagement(CreateManager(channel.Object)).PurgeJobs();

        Assert.AreEqual(3u, purged);
        channel.Verify(c => c.QueuePurge(JobManagement.JobQueueName), Times.Once);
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

    private static RabbitMqManager CreateManager(IModel channel)
    {
        var connection = new Mock<IConnection>();
        return new RabbitMqManager(
            connection.Object,
            channel,
            new ConnectionFactory { UserName = "guest", Password = "guest" });
    }

    private static Job CreateJob(string name) => new()
    {
        Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
        Name = name,
        CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        TaskId = Guid.Parse("11111111-2222-3333-4444-555555555555"),
        UserId = Guid.Parse("66666666-7777-8888-9999-aaaaaaaaaaaa"),
        Status = JobStatus.Queued,
        Steps = [],
    };

    private static void AssertJobsEqual(Job expected, Job actual)
    {
        Assert.AreEqual(expected.Id, actual.Id);
        Assert.AreEqual(expected.Name, actual.Name);
        Assert.AreEqual(expected.CreatedAt, actual.CreatedAt);
        Assert.AreEqual(expected.TaskId, actual.TaskId);
        Assert.AreEqual(expected.UserId, actual.UserId);
        Assert.AreEqual(expected.Status, actual.Status);
        CollectionAssert.AreEqual(expected.Steps, actual.Steps);
    }
}
