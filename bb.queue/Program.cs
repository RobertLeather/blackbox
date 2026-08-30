using bb.queue;
using RabbitMQ;

class Program
{
    static void Main(string[] args)
    {
        using (var manager = new RabbitMqManager("localhost", "guest", "guest"))
        {
            // Setup the configuration for RabbitMQ, if not present on startup.
            Setup.ConfigureRabbitMq(manager);

            // Ensure a queue exists
            manager.EnsureQueueExists("test_queue");

            // List all queues
            manager.ListQueues();

            // Get metrics for a specific queue
            manager.GetQueueMetrics("test_queue");

            // Delete a queue
            manager.DeleteQueue("test_queue");
        }
    }
}
