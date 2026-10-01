using System.Text.Json;
using bb.agent;
using bb.domain;
using bb.queue;

var hostname = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
var username = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME") ?? "guest";
var password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest";

using var rabbitMqManager = new RabbitMqManager(hostname, username, password);
Setup.ConfigureRabbitMq(rabbitMqManager);

var processor = new JobProcessor();
var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

rabbitMqManager.StartConsuming("job", message =>
{
    var job = JsonSerializer.Deserialize<Job>(message, jsonOptions)
        ?? throw new InvalidOperationException("Job message deserialized to null.");

    processor.ProcessJob(job);
});

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

Console.WriteLine("bb.agent is monitoring the job queue. Press Ctrl+C to stop.");
cts.Token.WaitHandle.WaitOne();
