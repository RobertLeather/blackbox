using bb.api;
using bb.db;
using bb.domain;
using bb.queue;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton(_ => new MongoService(
    MongoService.ResolveConnectionString(),
    MongoService.ResolveDatabaseName()));
builder.Services.AddSingleton<TaskTable>();
builder.Services.AddSingleton<UserTable>();
builder.Services.AddSingleton<TaskStepTable>();
builder.Services.AddSingleton<JobTable>();
builder.Services.AddSingleton<JobResultTable>();
builder.Services.AddSingleton<JobErrorTable>();
builder.Services.AddSingleton<PackageTable>();
builder.Services.AddSingleton<LicenseTable>();
builder.Services.AddSingleton<ReportTable>();
builder.Services.AddSingleton<CrashReportTable>();
builder.Services.AddSingleton<ScheduleTriggerTable>();
builder.Services.AddSingleton<bb.api.TaskFactory>();
builder.Services.AddSingleton<UserFactory>();
builder.Services.AddSingleton<TaskStepFactory>();
builder.Services.AddSingleton<JobFactory>();
builder.Services.AddSingleton<PackageFactory>();
builder.Services.AddSingleton<LicenseFactory>();
builder.Services.AddSingleton<ReportFactory>();
builder.Services.AddSingleton<CrashReportFactory>();
builder.Services.AddSingleton<ScheduleTriggerFactory>();
builder.Services.AddSingleton(_ => new JobMessageCodec());
builder.Services.AddSingleton(sp =>
{
    var host = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost";
    var username = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME") ?? "guest";
    var password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest";
    return new RabbitMqManager(host, username, password);
});
builder.Services.AddSingleton<JobManagement>();
builder.Services.AddSingleton<ResultManagement>();
builder.Services.AddSingleton<ErrorManagement>();
builder.Services.AddHostedService<ScheduleMonitorService>();

var app = builder.Build();

var queueManager = app.Services.GetRequiredService<RabbitMqManager>();
Setup.ConfigureRabbitMq(queueManager);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "bb.api v1");
        options.DocumentTitle = "bb.api";
    });
}

app.UseHttpsRedirection();

app.MapGet("/version", () => new Version(1, 0, 0))
    .WithName("version");

app.MapGet("/tasks", (bb.api.TaskFactory factory) => factory.GetAll())
    .WithName("GetTasks");

app.MapGet("/tasks/{taskId:guid}", (Guid taskId, bb.api.TaskFactory factory) =>
{
    var task = factory.GetById(taskId);
    return task is null ? Results.NotFound() : Results.Ok(task);
})
.WithName("GetTask");

// Integrity lookup: task id + catalog version (used when comparing local vs downloaded blueprints).
app.MapGet("/tasks/{taskId:guid}/versions/{version}", (Guid taskId, string version, bb.api.TaskFactory factory) =>
{
    var task = factory.GetByIdAndVersion(taskId, version);
    return task is null ? Results.NotFound() : Results.Ok(task);
})
.WithName("GetTaskByVersion");

app.MapGet("/tasks/by-version/{version}", (string version, bb.api.TaskFactory factory) =>
    factory.GetByVersion(version))
.WithName("GetTasksByVersion");

app.MapPost("/tasks", (bb.domain.Task task, bb.api.TaskFactory factory) =>
{
    try
    {
        var created = factory.Create(task);
        return Results.Created($"/tasks/{created.TaskId}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateTask");

app.MapPut("/tasks/{taskId:guid}", (Guid taskId, bb.domain.Task task, bb.api.TaskFactory factory) =>
{
    try
    {
        var updated = factory.Update(taskId, task);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("UpdateTask");

app.MapDelete("/tasks/{taskId:guid}", (Guid taskId, bb.api.TaskFactory factory) =>
{
    return factory.Delete(taskId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteTask");

// Job-create projection: TaskSteps without Command (title/description/on-failure/env).
app.MapGet("/tasks/{taskId:guid}/job-step-templates", (Guid taskId, bb.api.TaskFactory tasks, JobFactory jobs) =>
{
    if (tasks.GetById(taskId) is null)
    {
        return Results.NotFound();
    }

    return Results.Ok(jobs.GetStepTemplates(taskId));
})
.WithName("GetJobStepTemplates");

app.MapGet("/task-steps", (TaskStepFactory factory) => factory.GetAll())
    .WithName("GetTaskSteps");

app.MapGet("/task-steps/{taskStepId:guid}", (Guid taskStepId, TaskStepFactory factory) =>
{
    var step = factory.GetById(taskStepId);
    return step is null ? Results.NotFound() : Results.Ok(step);
})
.WithName("GetTaskStep");

app.MapPost("/task-steps", (bb.domain.TaskStep taskStep, TaskStepFactory factory) =>
{
    try
    {
        var created = factory.Create(taskStep);
        return Results.Created($"/task-steps/{created.TaskStepId}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateTaskStep");

app.MapPut("/task-steps/{taskStepId:guid}", (Guid taskStepId, bb.domain.TaskStep taskStep, TaskStepFactory factory) =>
{
    try
    {
        var updated = factory.Update(taskStepId, taskStep);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("UpdateTaskStep");

app.MapDelete("/task-steps/{taskStepId:guid}", (Guid taskStepId, TaskStepFactory factory) =>
{
    return factory.Delete(taskStepId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteTaskStep");

app.MapGet("/users", (UserFactory factory) => factory.GetAll())
    .WithName("GetUsers");

app.MapGet("/users/{userId:guid}", (Guid userId, UserFactory factory) =>
{
    var user = factory.GetById(userId);
    return user is null ? Results.NotFound() : Results.Ok(user);
})
.WithName("GetUser");

app.MapPost("/users", (bb.domain.User user, UserFactory factory) =>
{
    try
    {
        var created = factory.Create(user);
        return Results.Created($"/users/{created.Id}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateUser");

app.MapPut("/users/{userId:guid}", (Guid userId, bb.domain.User user, UserFactory factory) =>
{
    try
    {
        var updated = factory.Update(userId, user);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("UpdateUser");

app.MapDelete("/users/{userId:guid}", (Guid userId, UserFactory factory) =>
{
    return factory.Delete(userId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteUser");

app.MapGet("/jobs", (JobFactory factory) => factory.GetAll())
    .WithName("GetJobs");

app.MapGet("/jobs/{jobId:guid}", (Guid jobId, JobFactory factory) =>
{
    var detail = factory.GetDetail(jobId);
    return detail is null ? Results.NotFound() : Results.Ok(detail);
})
.WithName("GetJob");

app.MapPost("/jobs", (CreateJobRequest request, JobFactory factory) =>
{
    try
    {
        var job = factory.Create(request);
        return Results.Created($"/jobs/{job.Id}", job);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateJob");

app.MapGet("/packages", (PackageFactory factory) => factory.GetAll())
    .WithName("GetPackages");

app.MapGet("/packages/{packageId:guid}", (Guid packageId, PackageFactory factory) =>
{
    var package = factory.GetById(packageId);
    return package is null ? Results.NotFound() : Results.Ok(package);
})
.WithName("GetPackage");

app.MapPost("/packages", (Package package, PackageFactory factory) =>
{
    try
    {
        var created = factory.Create(package);
        return Results.Created($"/packages/{created.Id}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreatePackage");

app.MapPut("/packages/{packageId:guid}", (Guid packageId, Package package, PackageFactory factory) =>
{
    try
    {
        var updated = factory.Update(packageId, package);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("UpdatePackage");

app.MapDelete("/packages/{packageId:guid}", (Guid packageId, PackageFactory factory) =>
{
    return factory.Delete(packageId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeletePackage");

app.MapGet("/licenses", (LicenseFactory factory) => factory.GetAll())
    .WithName("GetLicenses");

app.MapGet("/licenses/{licenseId:guid}", (Guid licenseId, LicenseFactory factory) =>
{
    var license = factory.GetById(licenseId);
    return license is null ? Results.NotFound() : Results.Ok(license);
})
.WithName("GetLicense");

app.MapPost("/licenses", (License license, LicenseFactory factory) =>
{
    try
    {
        var created = factory.Create(license);
        return Results.Created($"/licenses/{created.Id}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateLicense");

app.MapPut("/licenses/{licenseId:guid}", (Guid licenseId, License license, LicenseFactory factory) =>
{
    try
    {
        var updated = factory.Update(licenseId, license);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("UpdateLicense");

app.MapDelete("/licenses/{licenseId:guid}", (Guid licenseId, LicenseFactory factory) =>
{
    return factory.Delete(licenseId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteLicense");

app.MapGet("/reports", (ReportFactory factory) => factory.GetAll())
    .WithName("GetReports");

app.MapGet("/reports/{reportId:guid}", (Guid reportId, ReportFactory factory) =>
{
    var report = factory.GetById(reportId);
    return report is null ? Results.NotFound() : Results.Ok(report);
})
.WithName("GetReport");

app.MapPost("/reports/generate", (GenerateReportRequest request, ReportFactory factory) =>
{
    try
    {
        var report = factory.Generate(request);
        return Results.Created($"/reports/{report.Id}", report);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("GenerateReport");

app.MapGet("/reports/{reportId:guid}/download", (Guid reportId, ReportFactory factory) =>
{
    var report = factory.GetById(reportId);
    if (report is null)
    {
        return Results.NotFound();
    }

    var (contentType, extension) = report.Format switch
    {
        ReportFormat.Html => ("text/html; charset=utf-8", "html"),
        ReportFormat.Text => ("text/plain; charset=utf-8", "txt"),
        _ => ("application/json; charset=utf-8", "json"),
    };

    var fileName = $"{SanitizeFileName(report.Title)}.{extension}";
    return Results.File(
        System.Text.Encoding.UTF8.GetBytes(report.Content),
        contentType,
        fileName);
})
.WithName("DownloadReport");

app.MapDelete("/reports/{reportId:guid}", (Guid reportId, ReportFactory factory) =>
{
    return factory.Delete(reportId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteReport");

app.MapGet("/crash-reports", (CrashReportFactory factory) => factory.GetAll())
    .WithName("GetCrashReports");

app.MapGet("/crash-reports/{crashReportId:guid}", (Guid crashReportId, CrashReportFactory factory) =>
{
    var crashReport = factory.GetById(crashReportId);
    return crashReport is null ? Results.NotFound() : Results.Ok(crashReport);
})
.WithName("GetCrashReport");

app.MapPost("/crash-reports", (CrashReport crashReport, CrashReportFactory factory) =>
{
    try
    {
        var created = factory.Ingest(crashReport);
        return Results.Created($"/crash-reports/{created.Id}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("IngestCrashReport");

app.MapDelete("/crash-reports/{crashReportId:guid}", (Guid crashReportId, CrashReportFactory factory) =>
{
    return factory.Delete(crashReportId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteCrashReport");

app.MapGet("/schedules", (ScheduleTriggerFactory factory) => factory.GetAll())
    .WithName("GetSchedules");

app.MapGet("/schedules/{scheduleId:guid}", (Guid scheduleId, ScheduleTriggerFactory factory) =>
{
    var schedule = factory.GetById(scheduleId);
    return schedule is null ? Results.NotFound() : Results.Ok(schedule);
})
.WithName("GetSchedule");

app.MapPost("/schedules", (ScheduleTrigger schedule, ScheduleTriggerFactory factory) =>
{
    try
    {
        var created = factory.Create(schedule);
        return Results.Created($"/schedules/{created.Id}", created);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("CreateSchedule");

app.MapPut("/schedules/{scheduleId:guid}", (Guid scheduleId, ScheduleTrigger schedule, ScheduleTriggerFactory factory) =>
{
    try
    {
        var updated = factory.Update(scheduleId, schedule);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
})
.WithName("UpdateSchedule");

app.MapDelete("/schedules/{scheduleId:guid}", (Guid scheduleId, ScheduleTriggerFactory factory) =>
{
    return factory.Delete(scheduleId) ? Results.NoContent() : Results.NotFound();
})
.WithName("DeleteSchedule");

app.Run();

static string SanitizeFileName(string title)
{
    var invalid = Path.GetInvalidFileNameChars();
    var cleaned = new string(title.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
    return string.IsNullOrWhiteSpace(cleaned) ? "report" : cleaned.Trim();
}
