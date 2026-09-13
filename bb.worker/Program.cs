using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

const string TaskQueue = "task";
const string ResultQueue = "result";
const string ErrorQueue = "error";

var hostname = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
var username = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest";
var password = Environment.GetEnvironmentVariable("RABBITMQ_PASS") ?? "guest";

var factory = new ConnectionFactory
{
    HostName = hostname,
    UserName = username,
    Password = password,
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
};

using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();

foreach (var queueName in new[] { TaskQueue, ResultQueue, ErrorQueue })
{
    channel.QueueDeclare(
        queue: queueName,
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null);
}

channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

var consumer = new EventingBasicConsumer(channel);
consumer.Received += (_, ea) =>
{
    var body = ea.Body.ToArray();
    try
    {
        var json = Encoding.UTF8.GetString(body);
        var work = TaskQueuePayload.Deserialize(json);

        Console.WriteLine($"Received task {work.TaskId}: {work.Title}");

        var resultBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            work.TaskId,
            Status = "completed"
        }));

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        channel.BasicPublish(
            exchange: string.Empty,
            routingKey: ResultQueue,
            basicProperties: properties,
            body: resultBytes);
        channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Task failed: {ex.Message}");

        var errorBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            Error = ex.Message,
            Payload = Encoding.UTF8.GetString(body)
        }));

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        channel.BasicPublish(
            exchange: string.Empty,
            routingKey: ErrorQueue,
            basicProperties: properties,
            body: errorBytes);
        channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
    }
};

channel.BasicConsume(queue: TaskQueue, autoAck: false, consumer: consumer);

Console.WriteLine($"Engine consuming '{TaskQueue}' on {hostname}. Ctrl+C to stop.");

var exit = new ManualResetEventSlim(false);
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    exit.Set();
};
exit.Wait();

