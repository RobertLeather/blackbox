using bb.agent;
using bb.db;
using bb.queue;

var hostname = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
var username = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME") ?? "guest";
var password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest";

var kaliHost = Environment.GetEnvironmentVariable("KALI_HOST") ?? "bb-kali";
var kaliPort = int.TryParse(Environment.GetEnvironmentVariable("KALI_PORT"), out var parsedPort)
    ? parsedPort
    : 22;
var kaliUsername = Environment.GetEnvironmentVariable("KALI_USERNAME") ?? "kaliuser";
var kaliPassword = Environment.GetEnvironmentVariable("KALI_PASSWORD") ?? "password";

using var rabbitMqManager = new RabbitMqManager(hostname, username, password);
Setup.ConfigureRabbitMq(rabbitMqManager);

var codec = new JobMessageCodec();
var jobManagement = new JobManagement(rabbitMqManager, codec);
var resultManagement = new ResultManagement(rabbitMqManager, codec);
var errorManagement = new ErrorManagement(rabbitMqManager, codec);

var mongoService = new MongoService();
var taskStepTable = new TaskStepTable(mongoService);
var jobTable = new JobTable(mongoService);
var jobResultTable = new JobResultTable(mongoService);
var jobErrorTable = new JobErrorTable(mongoService);
var crashReportTable = new CrashReportTable(mongoService);

Console.WriteLine($"Connecting to Kali SSH at {kaliHost}:{kaliPort} as {kaliUsername}...");
using var commandExecutor = new SshCommandExecutor(kaliHost, kaliPort, kaliUsername, kaliPassword);
Console.WriteLine("Connected to Kali SSH.");

var processor = new JobProcessor(
    taskStepTable,
    jobTable,
    jobResultTable,
    jobErrorTable,
    crashReportTable,
    resultManagement,
    errorManagement,
    commandExecutor,
    agentHost: Environment.GetEnvironmentVariable("AGENT_HOST") ?? Environment.MachineName);

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

Console.WriteLine("bb.agent is monitoring the job queue (single-threaded). Press Ctrl+C to stop.");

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
        // Outcome was published to the error queue inside ProcessJob when possible.
        // Do not requeue; a failed job stays failed for this PoC.
        try
        {
            jobManagement.Acknowledge(delivery);
        }
        catch (Exception ackEx)
        {
            Console.WriteLine($"Failed to acknowledge job {delivery.Job.Id}: {ackEx.Message}");
            jobManagement.Reject(delivery, requeue: false);
        }
    }
}
