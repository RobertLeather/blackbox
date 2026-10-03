namespace bb.domain;

public record JobResult
{
    public required Guid Id { get; set; }
    public required Guid JobId { get; set; }
    public required DateTime CompletedAt { get; set; }
    public required JobStatus Status { get; set; }
    public List<JobStepResult> Steps { get; set; } = new List<JobStepResult>();
}
