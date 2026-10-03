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
