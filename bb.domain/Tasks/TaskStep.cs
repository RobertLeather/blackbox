namespace bb.domain;

public record TaskStep
{
    public required Guid TaskStepId { get; set; }
    public required Guid TaskId { get; set; }
    public required int StepNumber { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public List<EnvironmentVariable> EnvironmentVariables { get; set; } = new List<EnvironmentVariable>();
}