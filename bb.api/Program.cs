using bb.api;
using bb.db;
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
builder.Services.AddSingleton<bb.api.TaskFactory>();
builder.Services.AddSingleton<UserFactory>();
builder.Services.AddSingleton<TaskStepFactory>();
builder.Services.AddSingleton<JobFactory>();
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

app.Run();
