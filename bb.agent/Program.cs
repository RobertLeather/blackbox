using bb.agent;
using bb.queue;

var hostname = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
var username = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME") ?? "guest";
var password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest";

using var rabbitMqManager = new RabbitMqManager(hostname, username, password);
Setup.ConfigureRabbitMq(rabbitMqManager);

var jobManagement = new JobManagement(rabbitMqManager);
var processor = new JobProcessor();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

Console.WriteLine("bb.agent is monitoring the job queue. Press Ctrl+C to stop.");

var idleWait = TimeSpan.FromSeconds(1);
while (!cts.Token.IsCancellationRequested)
{
    JobDelivery? delivery;
    try
    {
        delivery = jobManagement.GetNextJob();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to retrieve job from queue: {ex.Message}");
        cts.Token.WaitHandle.WaitOne(idleWait);
        continue;
    }

    if (delivery is null)
    {
        cts.Token.WaitHandle.WaitOne(idleWait);
        continue;
    }

    try
    {
        processor.ProcessJob(delivery.Job);
        jobManagement.Acknowledge(delivery);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to process job {delivery.Job.Id}: {ex.Message}");
        jobManagement.Reject(delivery, requeue: false);
    }
}
