using bb.domain;

namespace bb.queue;

public class ErrorManagement
{
    public const string ErrorQueueName = "error";

    private readonly RabbitMqManager _rabbitMqManager;
    private readonly JobMessageCodec _codec;

    public ErrorManagement(RabbitMqManager rabbitMqManager, JobMessageCodec? codec = null)
    {
        _rabbitMqManager = rabbitMqManager ?? throw new ArgumentNullException(nameof(rabbitMqManager));
        _codec = codec ?? new JobMessageCodec();
    }

    public void PublishError(JobError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var encoded = _codec.EncodeError(error);
        var properties = _rabbitMqManager.CreateBasicProperties();
        QueueMessageHeaders.Apply(properties, encoded);
        _rabbitMqManager.Publish(ErrorQueueName, encoded.Body, properties);
    }

    public JobError? GetNextError()
    {
        var delivery = _rabbitMqManager.BasicGet(ErrorQueueName, autoAck: false);
        if (delivery is null)
        {
            return null;
        }

        var (contentEncoding, zstdLevel, encrypted) = QueueMessageHeaders.Read(delivery.BasicProperties);
        var error = _codec.DecodeError(delivery.Body.ToArray(), contentEncoding, zstdLevel, encrypted);
        _rabbitMqManager.BasicAck(delivery.DeliveryTag);
        return error;
    }
}
