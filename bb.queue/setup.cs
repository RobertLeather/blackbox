using RabbitMQ.Client;

namespace bb.queue;

public static class Setup
{
    public static void ConfigureRabbitMq()
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            UserName = "guest",
            Password = "guest",
            Port = 5672
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        var queueNames = new[] { "task", "result", "error" };

        foreach (var queueName in queueNames)
        {
            channel.QueueDeclare(
                queue: queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);
        }
    }
}
