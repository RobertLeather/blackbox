namespace bb.domain;

// Define the TaskStep record
// The TaskStep is a single step in a Task, containing the definition of what will be executed to complete that step.

public record TaskStep
{
    public required Guid TaskStepId { get; set; }
    public required Guid TaskId { get; set; }
    public required int StepNumber { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public OnFailureEnum OnFailureAction { get; set; } = OnFailureEnum.Stop;
    public short RequeueCount { get; set; } = 0;
    public List<EnvironmentVariable> EnvironmentVariables { get; set; } = new List<EnvironmentVariable>();
}