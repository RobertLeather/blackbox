namespace bb.domain;

public record JobError
{
    public required Guid Id { get; set; }
    public required Guid JobId { get; set; }
    public required DateTime FailedAt { get; set; }
    public required string Message { get; set; }
    public string? StackTrace { get; set; }
    public int? StepNumber { get; set; }
}
