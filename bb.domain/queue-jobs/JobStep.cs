namespace bb.domain;

/// <summary>
/// Runtime copy of a TaskStep for a Job. Title, Description, Command, OnFailureAction,
/// RequeueCount, and env defaults are copied from the blueprint at job create time.
/// Job-create UI does not show or edit Command.
/// </summary>
public record JobStep
{
    public required Guid Id { get; set; }
    public required Guid JobId { get; set; }
    public required int StepNumber { get; set; }
    public required Guid TaskStepId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public OnFailureEnum OnFailureAction { get; set; } = OnFailureEnum.Stop;
    public short RequeueCount { get; set; } = 0;
    public List<EnvironmentVariable> EnvironmentVariables { get; set; } = new List<EnvironmentVariable>();
}
