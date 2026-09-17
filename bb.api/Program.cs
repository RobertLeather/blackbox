var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSingleton<bb.db.MongoService>();

var app = builder.Build();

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

app.Run();
