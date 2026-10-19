using EnvironmentVariable = bb.domain.EnvironmentVariable;
using Job = bb.domain.Job;
using JobError = bb.domain.JobError;
using JobResult = bb.domain.JobResult;

namespace bb.web.Services;

public sealed class JobDetail
{
    public required Job Job { get; set; }
    public JobResult? Result { get; set; }
    public JobError? Error { get; set; }
}

public sealed class CreateJobRequest
{
    public required Guid TaskId { get; set; }
    public required Guid UserId { get; set; }
    public string? Name { get; set; }
    public List<CreateJobStepRequest> Steps { get; set; } = [];
}

public sealed class CreateJobStepRequest
{
    public required Guid TaskStepId { get; set; }
    public List<EnvironmentVariable> EnvironmentVariables { get; set; } = [];
}

/// <summary>
/// TaskStep projection for job create: no Command field.
/// </summary>
public sealed class JobStepTemplate
{
    public required Guid TaskStepId { get; set; }
    public required Guid TaskId { get; set; }
    public required int StepNumber { get; set; }
    public required string Title { get; set; }
    public string Description { get; set; } = string.Empty;
    public bb.domain.OnFailureEnum OnFailureAction { get; set; } = bb.domain.OnFailureEnum.Stop;
    public short RequeueCount { get; set; } = 0;
    public List<EnvironmentVariable> EnvironmentVariables { get; set; } = [];
}

public sealed class ApiErrorResponse
{
    public string? Error { get; set; }
}

public sealed class GenerateReportRequest
{
    public required Guid JobId { get; set; }
    public Guid? GeneratedByUserId { get; set; }
    public string? Title { get; set; }
    public bb.domain.ReportFormat Format { get; set; } = bb.domain.ReportFormat.Json;
}
