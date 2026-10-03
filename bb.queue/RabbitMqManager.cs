using System;
using bb.domain;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;

public class RabbitMqManager : IDisposable
{
    private readonly IConnection _connection;
    private IModel _channel;
    private readonly ConnectionFactory _factory;

    public RabbitMqManager(string hostname, string username, string password)
    {
        var factory = new ConnectionFactory
        {
            HostName = hostname,
            UserName = username,
            Password = password
        };
        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _factory = factory;
    }

    internal RabbitMqManager(IConnection connection, IModel channel, ConnectionFactory factory)
    {
        _connection = connection;
        _channel = channel;
        _factory = factory;
    }

    // Create a queue if it doesn't exist
    public void EnsureQueueExists(string queueName)
    {
        if (!QueueExists(queueName))
        {
            _channel.QueueDeclare(queue: queueName,
                                 durable: true,
                                 exclusive: false,
                                 autoDelete: false,
                                 arguments: null);
            Console.WriteLine($"Queue {queueName} created.");
        }
        else
        {
            Console.WriteLine($"Queue {queueName} already exists.");
        }
    }

    // Delete a queue
    public void DeleteQueue(string queueName)
    {
        if (QueueExists(queueName))
        {
            _channel.QueueDelete(queue: queueName);
            Console.WriteLine($"Queue {queueName} deleted.");
        }
        else
        {
            Console.WriteLine($"Queue {queueName} does not exist.");
        }
    }

    // List all queues
    public void ListQueues()
    {
        var serverProperties = _connection.ServerProperties;
        if (serverProperties.ContainsKey("version"))
        {
            string? version = serverProperties["version"] as string;
            if (!string.IsNullOrEmpty(version))
            {
                Console.WriteLine($"RabbitMQ Server Version: {version}");
            }
        }

        // Example API endpoint for listing queues
        string apiEndpoint = "http://localhost:15672/api/queues";
        FetchQueueDetails(apiEndpoint, _factory.UserName, _factory.Password);
    }
    // Get basic metrics of a queue
    public void GetQueueMetrics(string queueName)
    {
        if (QueueExists(queueName))
        {
            var queueInfo = _channel.QueueDeclarePassive(queue: queueName);
            Console.WriteLine($"Queue Name: {queueName}");
            Console.WriteLine($"Messages Ready: {queueInfo.MessageCount}");
            Console.WriteLine($"Consumers Count: {queueInfo.ConsumerCount}");
        }
        else
        {
            Console.WriteLine($"Queue {queueName} does not exist.");
        }
    }

    // Subscribe to a queue and invoke onMessage for each delivered body.
    public void StartConsuming(string queueName, Action<string> onMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);
        ArgumentNullException.ThrowIfNull(onMessage);

        OpenChannel();
        EnsureQueueExists(queueName);
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += (_, eventArgs) =>
        {
            var message = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
            try
            {
                onMessage(message);
                _channel.BasicAck(eventArgs.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to process message from queue {queueName}: {ex.Message}");
                _channel.BasicNack(eventArgs.DeliveryTag, multiple: false, requeue: false);
            }
        };

        _channel.BasicConsume(queue: queueName, autoAck: false, consumer: consumer);
        Console.WriteLine($"Consuming queue {queueName}.");
    }

    public IBasicProperties CreateBasicProperties()
    {
        OpenChannel();
        return _channel.CreateBasicProperties();
    }

    public void Publish(string queueName, ReadOnlyMemory<byte> body, IBasicProperties properties)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);
        ArgumentNullException.ThrowIfNull(properties);

        OpenChannel();
        EnsureQueueExists(queueName);
        _channel.BasicPublish(
            exchange: string.Empty,
            routingKey: queueName,
            basicProperties: properties,
            body: body);
    }

    public BasicGetResult? BasicGet(string queueName, bool autoAck)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);

        OpenChannel();
        EnsureQueueExists(queueName);
        return _channel.BasicGet(queue: queueName, autoAck: autoAck);
    }

    public void BasicAck(ulong deliveryTag, bool multiple = false)
    {
        OpenChannel();
        _channel.BasicAck(deliveryTag, multiple);
    }

    public void BasicNack(ulong deliveryTag, bool multiple = false, bool requeue = false)
    {
        OpenChannel();
        _channel.BasicNack(deliveryTag, multiple, requeue);
    }

    public uint GetMessageCount(string queueName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);

        OpenChannel();
        var queueInfo = _channel.QueueDeclarePassive(queue: queueName);
        return queueInfo.MessageCount;
    }

    public uint PurgeQueue(string queueName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queueName);

        OpenChannel();
        return _channel.QueuePurge(queueName);
    }

    // Check if a queue exists
    private bool QueueExists(string queueName)
    {
        OpenChannel();

        try
        {
            _channel.QueueDeclarePassive(queue: queueName);
            return true;
        }
        catch (OperationInterruptedException ex) when (ex.ShutdownReason?.ReplyCode == 404)
        {
            // A passive declare for a missing queue makes the broker close the channel
            // (404 NOT_FOUND). Commands on that channel throw AlreadyClosedException.
            OpenChannel();
            return false;
        }
    }

    private void OpenChannel()
    {
        if (_channel is { IsOpen: true })
        {
            return;
        }

        _channel?.Dispose();
        _channel = _connection.CreateModel();
    }

    // Dispose method to close resources
    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
    }

    // Add a new private method to fetch queue details from the management API
    private async void FetchQueueDetails(string apiEndpoint, string username, string password)
    {
        using (HttpClient client = new HttpClient())
        {
            var byteArray = System.Text.Encoding.ASCII.GetBytes($"{username}:{password}");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

            HttpResponseMessage response = await client.GetAsync(apiEndpoint);
            if (response.IsSuccessStatusCode)
            {

                string responseBody = await response.Content.ReadAsStringAsync();
                // Parse the JSON and print queue details
                var queues = JsonSerializer.Deserialize<List<Queue>>(responseBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (queues != null)
                {
                    foreach (var queue in queues)
                    {
                        Console.WriteLine($"Queue Name: {queue.Name}");
                        Console.WriteLine($"Messages Ready: {queue.MessagesReady}");
                        Console.WriteLine($"Consumers Count: {queue.ConsumersCount}");
                    }
                }
            }
            else
            {
                Console.WriteLine($"Error fetching queue details: {response.StatusCode}");
            }
        }
    }
}
