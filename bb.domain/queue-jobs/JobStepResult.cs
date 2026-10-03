namespace bb.domain;

public record JobStepResult
{
    public required Guid JobStepId { get; set; }
    public required int StepNumber { get; set; }
    public required int ExitCode { get; set; }
    public string Stdout { get; set; } = string.Empty;
    public string Stderr { get; set; } = string.Empty;
    public required DateTime StartedAt { get; set; }
    public required DateTime CompletedAt { get; set; }
}
