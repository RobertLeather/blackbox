namespace bb.domain;

// Define the Task class for deserialization
public record Job
{
    public required Guid Id { get; set; }
    public required string Name { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required Guid TaskId { get; set; }
    public required Guid UserId { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Queued;
    public List<JobStep> Steps { get; set; } = new List<JobStep>();
}
