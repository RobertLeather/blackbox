using bb.queue;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<bb.db.MongoService>();
builder.Services.AddSingleton<bb.db.TaskTable>();
builder.Services.AddSingleton<bb.db.UserTable>();
builder.Services.AddSingleton<bb.db.TaskStepTable>();
builder.Services.AddSingleton<bb.api.TaskFactory>();
builder.Services.AddSingleton<bb.api.UserFactory>();
builder.Services.AddSingleton<bb.api.TaskStepFactory>();
builder.Services.AddSingleton(_ => new RabbitMqManager("localhost", "guest", "guest"));

var app = builder.Build();

var queueManager = app.Services.GetRequiredService<RabbitMqManager>();
// Setup the configuration for RabbitMQ, if not present on startup.
Setup.ConfigureRabbitMq(queueManager);

// Configure the HTTP request pipeline.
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

app.MapGet("/version", () =>
{
    var version = new Version(1, 0, 0);
    return version;
})
.WithName("version");

app.MapGet("/tasks", (bb.api.TaskFactory factory) => factory.GetAll())
    .WithName("GetTasks");

app.MapGet("/tasks/{taskId:guid}", (Guid taskId, bb.api.TaskFactory factory) =>
{
    var task = factory.GetById(taskId);
    return task is null ? Results.NotFound() : Results.Ok(task);
})
.WithName("GetTask");



app.Run();
