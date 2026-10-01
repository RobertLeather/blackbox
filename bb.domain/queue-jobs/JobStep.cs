namespace bb.domain;

public record JobStep
{
    public required Guid Id { get; set; }
    public required Guid JobId { get; set; }
    public required int StepNumber { get; set; }
    public required Guid TaskStepId { get; set; }
    public List<EnvironmentVariable> EnvironmentVariables { get; set; } = new List<EnvironmentVariable>();
}