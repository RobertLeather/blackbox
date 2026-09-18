namespace bb.domain;

// Define the Task class for deserialization
public record Task
{
    public required Guid TaskId { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
}
