using bb.domain;

namespace bb.queue;

public class ResultManagement
{
    public const string ResultQueueName = "result";

    private readonly RabbitMqManager _rabbitMqManager;
    private readonly JobMessageCodec _codec;

    public ResultManagement(RabbitMqManager rabbitMqManager, JobMessageCodec? codec = null)
    {
        _rabbitMqManager = rabbitMqManager ?? throw new ArgumentNullException(nameof(rabbitMqManager));
        _codec = codec ?? new JobMessageCodec();
    }

    public void PublishResult(JobResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var encoded = _codec.EncodeResult(result);
        var properties = _rabbitMqManager.CreateBasicProperties();
        QueueMessageHeaders.Apply(properties, encoded);
        _rabbitMqManager.Publish(ResultQueueName, encoded.Body, properties);
    }

    public JobResult? GetNextResult()
    {
        var delivery = _rabbitMqManager.BasicGet(ResultQueueName, autoAck: false);
        if (delivery is null)
        {
            return null;
        }

        var (contentEncoding, zstdLevel, encrypted) = QueueMessageHeaders.Read(delivery.BasicProperties);
        var result = _codec.DecodeResult(delivery.Body.ToArray(), contentEncoding, zstdLevel, encrypted);
        _rabbitMqManager.BasicAck(delivery.DeliveryTag);
        return result;
    }
}
