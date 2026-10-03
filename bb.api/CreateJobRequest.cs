namespace bb.api;

public record CreateJobRequest
{
    public required Guid TaskId { get; set; }
    public required Guid UserId { get; set; }
    public string? Name { get; set; }
    public List<CreateJobStepRequest> Steps { get; set; } = [];
}

public record CreateJobStepRequest
{
    public required Guid TaskStepId { get; set; }
    public List<bb.domain.EnvironmentVariable> EnvironmentVariables { get; set; } = [];
}
