namespace bb.api;

public record CreateJobRequest
{
    public required Guid TaskId { get; set; }
    public required Guid UserId { get; set; }
    public string? Name { get; set; }
    /// <summary>
    /// Optional per-step environment overrides keyed by TaskStepId.
    /// Command is not accepted here; JobFactory copies it from each TaskStep onto the JobStep.
    /// </summary>
    public List<CreateJobStepRequest> Steps { get; set; } = [];
}

public record CreateJobStepRequest
{
    public required Guid TaskStepId { get; set; }
    public List<bb.domain.EnvironmentVariable> EnvironmentVariables { get; set; } = [];
}

/// <summary>
/// TaskStep projection for job-create UI: title, description, on-failure policy, and env defaults.
/// Omits Command so end-user surfaces never receive the blueprint shell command.
/// </summary>
public record JobStepTemplate
{
    public required Guid TaskStepId { get; set; }
    public required Guid TaskId { get; set; }
    public required int StepNumber { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public bb.domain.OnFailureEnum OnFailureAction { get; set; } = bb.domain.OnFailureEnum.Stop;
    public short RequeueCount { get; set; } = 0;
    public List<bb.domain.EnvironmentVariable> EnvironmentVariables { get; set; } = [];
}
