var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<bb.db.MongoService>();
builder.Services.AddSingleton<bb.db.IDatabaseFactory, bb.db.ConcreteDatabaseFactory>();
builder.Services.AddSingleton(sp => sp.GetRequiredService<bb.db.IDatabaseFactory>().CreateTaskRepository());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/version", () =>
{
var version = new Version(1, 0, 0);
    return version;
})
.WithName("version");

app.Run();
