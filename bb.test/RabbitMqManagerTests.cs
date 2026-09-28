using Moq;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace bb.test;

[TestClass]
public sealed class RabbitMqManagerTests
{
    [TestMethod]
    public void EnsureQueueExists_creates_missing_task_queue_after_broker_closes_channel()
    {
        // Passive declare of a queue that is not in vhost '/' makes the broker
        // close the channel: 404 NOT_FOUND, class 50 (queue), method 10 (declare).
        // The next command on that channel is AlreadyClosedException.
        var reason = new ShutdownEventArgs(
            ShutdownInitiator.Peer,
            404,
            "NOT_FOUND - no queue 'task' in vhost '/'",
            classId: 50,
            methodId: 10,
            cause: null);

        var channelOpen = true;
        var closedChannel = new Mock<IModel>();
        closedChannel.SetupGet(channel => channel.IsOpen).Returns(() => channelOpen);
        closedChannel
            .Setup(channel => channel.QueueDeclarePassive("task"))
            .Callback(() => channelOpen = false)
            .Throws(new OperationInterruptedException(reason));
        closedChannel
            .Setup(channel => channel.QueueDeclare("task", true, false, false, null))
            .Throws(new AlreadyClosedException(reason));

        var replacementChannel = new Mock<IModel>();
        replacementChannel.SetupGet(channel => channel.IsOpen).Returns(true);
        replacementChannel
            .Setup(channel => channel.QueueDeclare("task", true, false, false, null))
            .Returns(new QueueDeclareOk("task", 0, 0));

        var connection = new Mock<IConnection>();
        connection.Setup(broker => broker.CreateModel()).Returns(replacementChannel.Object);

        using var manager = new RabbitMqManager(
            connection.Object,
            closedChannel.Object,
            new ConnectionFactory { UserName = "guest", Password = "guest" });

        manager.EnsureQueueExists("task");

        replacementChannel.Verify(
            channel => channel.QueueDeclare("task", true, false, false, null),
            Times.Once);
        closedChannel.Verify(
            channel => channel.QueueDeclare("task", true, false, false, null),
            Times.Never);
    }
}
