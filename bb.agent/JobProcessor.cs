using bb.domain;
using bb.queue;

namespace bb.agent;

public class JobProcessor
{
    private readonly bb.db.TaskStepTable _taskSteps;
    private readonly bb.db.JobTable _jobs;
    private readonly bb.db.JobResultTable _results;
    private readonly bb.db.JobErrorTable _errors;
    private readonly bb.db.CrashReportTable _crashReports;
    private readonly ResultManagement _resultsQueue;
    private readonly ErrorManagement _errorsQueue;
    private readonly ICommandExecutor _commandExecutor;
    private readonly string _agentHost;

    public JobProcessor(
        bb.db.TaskStepTable taskSteps,
        bb.db.JobTable jobs,
        bb.db.JobResultTable results,
        bb.db.JobErrorTable errors,
        bb.db.CrashReportTable crashReports,
        ResultManagement resultsQueue,
        ErrorManagement errorsQueue,
        ICommandExecutor commandExecutor,
        string? agentHost = null)
    {
        _taskSteps = taskSteps;
        _jobs = jobs;
        _results = results;
        _errors = errors;
        _crashReports = crashReports;
        _resultsQueue = resultsQueue;
        _errorsQueue = errorsQueue;
        _commandExecutor = commandExecutor;
        _agentHost = string.IsNullOrWhiteSpace(agentHost)
            ? Environment.MachineName
            : agentHost;
    }

    public void ProcessJob(Job job)
    {
        ArgumentNullException.ThrowIfNull(job);

        Console.WriteLine(
            $"Processing job {job.Id} ({job.Name}) for task {job.TaskId} with {job.Steps.Count} step(s).");

        _jobs.UpdateStatus(job.Id, JobStatus.Running);

        var stepResults = new List<JobStepResult>();

        try
        {
            foreach (var step in job.Steps.OrderBy(step => step.StepNumber))
            {
                var template = _taskSteps.GetById(step.TaskStepId)
                    ?? throw new InvalidOperationException(
                        $"Task step '{step.TaskStepId}' was not found for job '{job.Id}'.");

                if (string.IsNullOrWhiteSpace(template.Command))
                {
                    throw new InvalidOperationException(
                        $"Task step '{template.TaskStepId}' has no command to execute.");
                }

                var environment = step.EnvironmentVariables
                    .GroupBy(variable => variable.Name, StringComparer.Ordinal)
                    .ToDictionary(group => group.Key, group => group.Last().Value, StringComparer.Ordinal);

                var startedAt = DateTime.UtcNow;
                var execution = _commandExecutor.Execute(template.Command, environment);
                var completedAt = DateTime.UtcNow;

                stepResults.Add(new JobStepResult
                {
                    JobStepId = step.Id,
                    StepNumber = step.StepNumber,
                    ExitCode = execution.ExitCode,
                    Stdout = execution.Stdout,
                    Stderr = execution.Stderr,
                    StartedAt = startedAt,
                    CompletedAt = completedAt,
                });

                if (execution.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        $"Step {step.StepNumber} exited with code {execution.ExitCode}: {execution.Stderr}");
                }
            }

            var result = new JobResult
            {
                Id = Guid.NewGuid(),
                JobId = job.Id,
                CompletedAt = DateTime.UtcNow,
                Status = JobStatus.Succeeded,
                Steps = stepResults,
            };

            _results.Create(result);
            _resultsQueue.PublishResult(result);
            _jobs.UpdateStatus(job.Id, JobStatus.Succeeded);
        }
        catch (Exception ex)
        {
            var failedStep = stepResults.LastOrDefault()?.StepNumber;
            var error = new JobError
            {
                Id = Guid.NewGuid(),
                JobId = job.Id,
                FailedAt = DateTime.UtcNow,
                Message = ex.Message,
                StackTrace = ex.ToString(),
                StepNumber = failedStep,
            };

            _errors.Create(error);
            _errorsQueue.PublishError(error);
            _jobs.UpdateStatus(job.Id, JobStatus.Failed);

            _crashReports.Create(new CrashReport
            {
                Id = Guid.NewGuid(),
                JobId = job.Id,
                AgentHost = _agentHost,
                Message = ex.Message,
                StackTrace = ex.ToString(),
                Source = "agent",
                OccurredAt = DateTime.UtcNow,
                ReceivedAt = DateTime.UtcNow,
            });

            throw;
        }
    }
}
