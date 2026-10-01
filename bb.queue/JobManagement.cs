using bb.domain;
using RabbitMQ.Client;

namespace bb.queue;

public class JobManagement
{
    public const string JobQueueName = "job";

    private readonly RabbitMqManager _rabbitMqManager;
    private readonly JobMessageCodec _codec = new();

    public JobManagement(RabbitMqManager rabbitMqManager)
    {
        _rabbitMqManager = rabbitMqManager ?? throw new ArgumentNullException(nameof(rabbitMqManager));
    }

    public void AddJob(Job job)
    {
        ArgumentNullException.ThrowIfNull(job);

        var encoded = _codec.Encode(job);
        var properties = _rabbitMqManager.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = encoded.ContentType;
        properties.ContentEncoding = encoded.ContentEncoding;
        properties.Headers = new Dictionary<string, object>
        {
            [JobMessageCodec.HeaderEncrypted] = encoded.Encrypted,
        };

        if (encoded.ZstdLevel is int level)
        {
            properties.Headers[JobMessageCodec.HeaderZstdLevel] = level;
        }

        _rabbitMqManager.Publish(JobQueueName, encoded.Body, properties);
    }

    public JobDelivery? GetNextJob()
    {
        var result = _rabbitMqManager.BasicGet(JobQueueName, autoAck: false);
        if (result is null)
        {
            return null;
        }

        var job = DecodeDelivery(result);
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

    private Job DecodeDelivery(BasicGetResult result)
    {
        var properties = result.BasicProperties;
        var contentEncoding = properties?.ContentEncoding;
        var headers = properties?.Headers;

        int? zstdLevel = null;
        if (headers is not null &&
            headers.TryGetValue(JobMessageCodec.HeaderZstdLevel, out var levelValue) &&
            levelValue is not null)
        {
            zstdLevel = Convert.ToInt32(levelValue);
        }

        var encrypted = false;
        if (headers is not null &&
            headers.TryGetValue(JobMessageCodec.HeaderEncrypted, out var encryptedValue) &&
            encryptedValue is not null)
        {
            encrypted = encryptedValue switch
            {
                bool flag => flag,
                byte[] bytes when bytes.Length == 1 => bytes[0] != 0,
                _ => Convert.ToBoolean(encryptedValue),
            };
        }

        return _codec.Decode(result.Body.ToArray(), contentEncoding, zstdLevel, encrypted);
    }
}
