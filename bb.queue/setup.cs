using RabbitMQ.Client;

namespace bb.queue;

public static class Setup
{
    public static void ConfigureRabbitMq(RabbitMqManager rabbitMqManager)
    {
        var queueNames = new[] { "job", "result", "error" };

        foreach (var queueName in queueNames)
        {
            rabbitMqManager.EnsureQueueExists(queueName);
        }
    }
}
