namespace bb.domain;

// Define the Queue class for deserialization
public record Queue
{
    public enum Status
    {
        Closed,
        Working,
        Waiting
    }

    public required string Name { get; set; }
    public int MessagesReady { get; set; }
    public int ConsumersCount { get; set; }
}
