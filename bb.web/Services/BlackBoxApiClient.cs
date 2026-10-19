using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskModel = bb.domain.Task;
using TaskStep = bb.domain.TaskStep;
using User = bb.domain.User;
using Job = bb.domain.Job;
using Package = bb.domain.Package;
using License = bb.domain.License;
using Report = bb.domain.Report;
using CrashReport = bb.domain.CrashReport;
using ScheduleTrigger = bb.domain.ScheduleTrigger;

namespace bb.web.Services;

public sealed class BlackBoxApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly HttpClient _http;

    public BlackBoxApiClient(HttpClient http)
    {
        _http = http;
    }

    public Task<IReadOnlyList<TaskModel>> GetTasksAsync(CancellationToken cancellationToken = default)
        => GetListAsync<TaskModel>("tasks", cancellationToken);

    public Task<TaskModel?> GetTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<TaskModel>($"tasks/{taskId}", cancellationToken);

    public Task<TaskModel?> GetTaskByVersionAsync(Guid taskId, string version, CancellationToken cancellationToken = default)
        => GetOrNullAsync<TaskModel>($"tasks/{taskId}/versions/{Uri.EscapeDataString(version)}", cancellationToken);

    public Task<IReadOnlyList<TaskModel>> GetTasksByVersionAsync(string version, CancellationToken cancellationToken = default)
        => GetListAsync<TaskModel>($"tasks/by-version/{Uri.EscapeDataString(version)}", cancellationToken);

    public Task<TaskModel> CreateTaskAsync(TaskModel task, CancellationToken cancellationToken = default)
        => PostAsync<TaskModel, TaskModel>("tasks", task, cancellationToken);

    public Task<TaskModel> UpdateTaskAsync(Guid taskId, TaskModel task, CancellationToken cancellationToken = default)
        => PutAsync<TaskModel, TaskModel>($"tasks/{taskId}", task, cancellationToken);

    public Task DeleteTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
        => DeleteAsync($"tasks/{taskId}", cancellationToken);

    /// <summary>
    /// TaskSteps for job create without Command (title/description/on-failure/env).
    /// </summary>
    public Task<IReadOnlyList<JobStepTemplate>> GetJobStepTemplatesAsync(Guid taskId, CancellationToken cancellationToken = default)
        => GetListAsync<JobStepTemplate>($"tasks/{taskId}/job-step-templates", cancellationToken);

    public Task<IReadOnlyList<TaskStep>> GetTaskStepsAsync(CancellationToken cancellationToken = default)
        => GetListAsync<TaskStep>("task-steps", cancellationToken);

    public Task<TaskStep?> GetTaskStepAsync(Guid taskStepId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<TaskStep>($"task-steps/{taskStepId}", cancellationToken);

    public Task<TaskStep> CreateTaskStepAsync(TaskStep step, CancellationToken cancellationToken = default)
        => PostAsync<TaskStep, TaskStep>("task-steps", step, cancellationToken);

    public Task<TaskStep> UpdateTaskStepAsync(Guid taskStepId, TaskStep step, CancellationToken cancellationToken = default)
        => PutAsync<TaskStep, TaskStep>($"task-steps/{taskStepId}", step, cancellationToken);

    public Task DeleteTaskStepAsync(Guid taskStepId, CancellationToken cancellationToken = default)
        => DeleteAsync($"task-steps/{taskStepId}", cancellationToken);

    public Task<IReadOnlyList<Job>> GetJobsAsync(CancellationToken cancellationToken = default)
        => GetListAsync<Job>("jobs", cancellationToken);

    public Task<JobDetail?> GetJobAsync(Guid jobId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<JobDetail>($"jobs/{jobId}", cancellationToken);

    public Task<Job> CreateJobAsync(CreateJobRequest request, CancellationToken cancellationToken = default)
        => PostAsync<CreateJobRequest, Job>("jobs", request, cancellationToken);

    public Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken cancellationToken = default)
        => GetListAsync<User>("users", cancellationToken);

    public Task<User?> GetUserAsync(Guid userId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<User>($"users/{userId}", cancellationToken);

    public Task<User> CreateUserAsync(User user, CancellationToken cancellationToken = default)
        => PostAsync<User, User>("users", user, cancellationToken);

    public Task<User> UpdateUserAsync(Guid userId, User user, CancellationToken cancellationToken = default)
        => PutAsync<User, User>($"users/{userId}", user, cancellationToken);

    public Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default)
        => DeleteAsync($"users/{userId}", cancellationToken);

    public Task<IReadOnlyList<Package>> GetPackagesAsync(CancellationToken cancellationToken = default)
        => GetListAsync<Package>("packages", cancellationToken);

    public Task<Package?> GetPackageAsync(Guid packageId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<Package>($"packages/{packageId}", cancellationToken);

    public Task<Package> CreatePackageAsync(Package package, CancellationToken cancellationToken = default)
        => PostAsync<Package, Package>("packages", package, cancellationToken);

    public Task<Package> UpdatePackageAsync(Guid packageId, Package package, CancellationToken cancellationToken = default)
        => PutAsync<Package, Package>($"packages/{packageId}", package, cancellationToken);

    public Task DeletePackageAsync(Guid packageId, CancellationToken cancellationToken = default)
        => DeleteAsync($"packages/{packageId}", cancellationToken);

    public Task<IReadOnlyList<License>> GetLicensesAsync(CancellationToken cancellationToken = default)
        => GetListAsync<License>("licenses", cancellationToken);

    public Task<License?> GetLicenseAsync(Guid licenseId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<License>($"licenses/{licenseId}", cancellationToken);

    public Task<License> CreateLicenseAsync(License license, CancellationToken cancellationToken = default)
        => PostAsync<License, License>("licenses", license, cancellationToken);

    public Task<License> UpdateLicenseAsync(Guid licenseId, License license, CancellationToken cancellationToken = default)
        => PutAsync<License, License>($"licenses/{licenseId}", license, cancellationToken);

    public Task DeleteLicenseAsync(Guid licenseId, CancellationToken cancellationToken = default)
        => DeleteAsync($"licenses/{licenseId}", cancellationToken);

    public Task<IReadOnlyList<Report>> GetReportsAsync(CancellationToken cancellationToken = default)
        => GetListAsync<Report>("reports", cancellationToken);

    public Task<Report?> GetReportAsync(Guid reportId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<Report>($"reports/{reportId}", cancellationToken);

    public Task<Report> GenerateReportAsync(GenerateReportRequest request, CancellationToken cancellationToken = default)
        => PostAsync<GenerateReportRequest, Report>("reports/generate", request, cancellationToken);

    public Task DeleteReportAsync(Guid reportId, CancellationToken cancellationToken = default)
        => DeleteAsync($"reports/{reportId}", cancellationToken);

    public async Task<byte[]> DownloadReportAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        using var response = await _http.GetAsync($"reports/{reportId}/download", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public Task<IReadOnlyList<CrashReport>> GetCrashReportsAsync(CancellationToken cancellationToken = default)
        => GetListAsync<CrashReport>("crash-reports", cancellationToken);

    public Task<CrashReport?> GetCrashReportAsync(Guid crashReportId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<CrashReport>($"crash-reports/{crashReportId}", cancellationToken);

    public Task<CrashReport> IngestCrashReportAsync(CrashReport crashReport, CancellationToken cancellationToken = default)
        => PostAsync<CrashReport, CrashReport>("crash-reports", crashReport, cancellationToken);

    public Task DeleteCrashReportAsync(Guid crashReportId, CancellationToken cancellationToken = default)
        => DeleteAsync($"crash-reports/{crashReportId}", cancellationToken);

    public Task<IReadOnlyList<ScheduleTrigger>> GetSchedulesAsync(CancellationToken cancellationToken = default)
        => GetListAsync<ScheduleTrigger>("schedules", cancellationToken);

    public Task<ScheduleTrigger?> GetScheduleAsync(Guid scheduleId, CancellationToken cancellationToken = default)
        => GetOrNullAsync<ScheduleTrigger>($"schedules/{scheduleId}", cancellationToken);

    public Task<ScheduleTrigger> CreateScheduleAsync(ScheduleTrigger schedule, CancellationToken cancellationToken = default)
        => PostAsync<ScheduleTrigger, ScheduleTrigger>("schedules", schedule, cancellationToken);

    public Task<ScheduleTrigger> UpdateScheduleAsync(Guid scheduleId, ScheduleTrigger schedule, CancellationToken cancellationToken = default)
        => PutAsync<ScheduleTrigger, ScheduleTrigger>($"schedules/{scheduleId}", schedule, cancellationToken);

    public Task DeleteScheduleAsync(Guid scheduleId, CancellationToken cancellationToken = default)
        => DeleteAsync($"schedules/{scheduleId}", cancellationToken);

    private async Task<IReadOnlyList<T>> GetListAsync<T>(string path, CancellationToken cancellationToken)
    {
        var items = await _http.GetFromJsonAsync<List<T>>(path, JsonOptions, cancellationToken);
        return items ?? [];
    }

    private async Task<T?> GetOrNullAsync<T>(string path, CancellationToken cancellationToken)
        where T : class
    {
        using var response = await _http.GetAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
    }

    private async Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken)
    {
        using var response = await _http.PostAsJsonAsync(path, body, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
        return result ?? throw new InvalidOperationException($"API returned an empty body for POST {path}.");
    }

    private async Task<TResponse> PutAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken)
    {
        using var response = await _http.PutAsJsonAsync(path, body, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
        return result ?? throw new InvalidOperationException($"API returned an empty body for PUT {path}.");
    }

    private async Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        using var response = await _http.DeleteAsync(path, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        string? apiError = null;
        try
        {
            apiError = JsonSerializer.Deserialize<ApiErrorResponse>(payload, JsonOptions)?.Error;
        }
        catch (JsonException)
        {
            // Fall back to raw body below.
        }

        var message = string.IsNullOrWhiteSpace(apiError)
            ? $"API request failed ({(int)response.StatusCode} {response.ReasonPhrase})."
            : apiError;

        throw new HttpRequestException(message, null, response.StatusCode);
    }
}
