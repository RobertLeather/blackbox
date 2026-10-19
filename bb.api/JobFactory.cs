using bb.domain;
using bb.queue;

namespace bb.api;

public class JobFactory
{
    private readonly bb.db.JobTable _jobs;
    private readonly bb.db.JobResultTable _results;
    private readonly bb.db.JobErrorTable _errors;
    private readonly bb.db.TaskTable _tasks;
    private readonly bb.db.TaskStepTable _taskSteps;
    private readonly JobManagement _jobManagement;

    public JobFactory(
        bb.db.JobTable jobs,
        bb.db.JobResultTable results,
        bb.db.JobErrorTable errors,
        bb.db.TaskTable tasks,
        bb.db.TaskStepTable taskSteps,
        JobManagement jobManagement)
    {
        _jobs = jobs;
        _results = results;
        _errors = errors;
        _tasks = tasks;
        _taskSteps = taskSteps;
        _jobManagement = jobManagement;
    }

    public IReadOnlyList<Job> GetAll() => _jobs.GetAll();

    public Job? GetById(Guid jobId) => _jobs.GetById(jobId);

    public JobDetail? GetDetail(Guid jobId)
    {
        var job = _jobs.GetById(jobId);
        if (job is null)
        {
            return null;
        }

        return new JobDetail
        {
            Job = job,
            Result = _results.GetByJobId(jobId),
            Error = _errors.GetByJobId(jobId),
        };
    }

    public Job Create(CreateJobRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var task = _tasks.GetById(request.TaskId)
            ?? throw new InvalidOperationException($"Task '{request.TaskId}' was not found.");

        var templateSteps = _taskSteps.GetAll()
            .Where(step => step.TaskId == request.TaskId)
            .OrderBy(step => step.StepNumber)
            .ToList();

        if (templateSteps.Count == 0 && task.Steps.Count > 0)
        {
            templateSteps = task.Steps.OrderBy(step => step.StepNumber).ToList();
        }

        if (templateSteps.Count == 0)
        {
            throw new InvalidOperationException($"Task '{request.TaskId}' has no steps to execute.");
        }

        var overrides = request.Steps.ToDictionary(step => step.TaskStepId);

        var jobId = Guid.NewGuid();
        var job = new Job
        {
            Id = jobId,
            Name = string.IsNullOrWhiteSpace(request.Name) ? task.Title : request.Name.Trim(),
            CreatedAt = DateTime.UtcNow,
            TaskId = task.TaskId,
            UserId = request.UserId,
            Status = JobStatus.Queued,
            Steps = templateSteps.Select(step =>
            {
                overrides.TryGetValue(step.TaskStepId, out var stepRequest);
                var env = MergeEnvironmentVariables(step.EnvironmentVariables, stepRequest?.EnvironmentVariables);
                return new JobStep
                {
                    Id = Guid.NewGuid(),
                    JobId = jobId,
                    StepNumber = step.StepNumber,
                    TaskStepId = step.TaskStepId,
                    Title = step.Title,
                    Description = step.Description,
                    Command = step.Command,
                    OnFailureAction = step.OnFailureAction,
                    RequeueCount = step.RequeueCount,
                    EnvironmentVariables = env,
                };
            }).ToList(),
        };

        _jobs.Create(job);
        _jobManagement.AddJob(job);
        return job;
    }

    /// <summary>
    /// Returns TaskStep projections without Command for job-create UI.
    /// Includes on-failure policy. Command is still copied onto JobStep when Create runs.
    /// </summary>
    public IReadOnlyList<JobStepTemplate> GetStepTemplates(Guid taskId)
    {
        var task = _tasks.GetById(taskId);
        if (task is null)
        {
            return [];
        }

        var templateSteps = _taskSteps.GetAll()
            .Where(step => step.TaskId == taskId)
            .OrderBy(step => step.StepNumber)
            .ToList();

        if (templateSteps.Count == 0 && task.Steps.Count > 0)
        {
            templateSteps = task.Steps.OrderBy(step => step.StepNumber).ToList();
        }

        return templateSteps
            .Select(step => new JobStepTemplate
            {
                TaskStepId = step.TaskStepId,
                TaskId = step.TaskId,
                StepNumber = step.StepNumber,
                Title = step.Title,
                Description = step.Description,
                OnFailureAction = step.OnFailureAction,
                RequeueCount = step.RequeueCount,
                EnvironmentVariables = step.EnvironmentVariables
                    .Select(variable => new EnvironmentVariable { Name = variable.Name, Value = variable.Value })
                    .ToList(),
            })
            .ToList();
    }

    private static List<EnvironmentVariable> MergeEnvironmentVariables(
        IEnumerable<EnvironmentVariable> defaults,
        IEnumerable<EnvironmentVariable>? overrides)
    {
        var merged = defaults
            .GroupBy(variable => variable.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last().Value, StringComparer.Ordinal);

        if (overrides is not null)
        {
            foreach (var variable in overrides)
            {
                merged[variable.Name] = variable.Value;
            }
        }

        return merged
            .Select(pair => new EnvironmentVariable { Name = pair.Key, Value = pair.Value })
            .ToList();
    }
}

public record JobDetail
{
    public required Job Job { get; set; }
    public JobResult? Result { get; set; }
    public JobError? Error { get; set; }
}
