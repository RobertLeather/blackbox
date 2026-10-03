using bb.domain;
using RabbitMQ.Client;

namespace bb.queue;

public class JobManagement
{
    public const string JobQueueName = "job";

    private readonly RabbitMqManager _rabbitMqManager;
    private readonly JobMessageCodec _codec;

    public JobManagement(RabbitMqManager rabbitMqManager, JobMessageCodec? codec = null)
    {
        _rabbitMqManager = rabbitMqManager ?? throw new ArgumentNullException(nameof(rabbitMqManager));
        _codec = codec ?? new JobMessageCodec();
    }

    public void AddJob(Job job)
    {
        ArgumentNullException.ThrowIfNull(job);

        var encoded = _codec.Encode(job);
        var properties = _rabbitMqManager.CreateBasicProperties();
        QueueMessageHeaders.Apply(properties, encoded);
        _rabbitMqManager.Publish(JobQueueName, encoded.Body, properties);
    }

    public JobDelivery? GetNextJob()
    {
        var result = _rabbitMqManager.BasicGet(JobQueueName, autoAck: false);
        if (result is null)
        {
            return null;
        }

        var (contentEncoding, zstdLevel, encrypted) = QueueMessageHeaders.Read(result.BasicProperties);
        var job = _codec.Decode(result.Body.ToArray(), contentEncoding, zstdLevel, encrypted);
        return new JobDelivery
        {
            Job = job,
            DeliveryTag = result.DeliveryTag,
        };
    }

    public void Acknowledge(JobDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        _rabbitMqManager.BasicAck(delivery.DeliveryTag);
    }

    public void Reject(JobDelivery delivery, bool requeue = false)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        _rabbitMqManager.BasicNack(delivery.DeliveryTag, multiple: false, requeue: requeue);
    }

    public uint GetPendingJobCount() => _rabbitMqManager.GetMessageCount(JobQueueName);

    public uint PurgeJobs() => _rabbitMqManager.PurgeQueue(JobQueueName);
}
