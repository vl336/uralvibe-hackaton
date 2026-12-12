using HrAssistant.Api;
using HrAssistant.Data;

var builder = WebApplication.CreateBuilder(args);
var applicationDb = builder.Configuration.GetConnectionString("Application");

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddApiFeatures(applicationDb);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    if (!string.IsNullOrWhiteSpace(applicationDb))
    {
        DatabaseMigrator.Migrate(applicationDb);
    }

    app.MapOpenApi();
}

app.MapControllers();
app.Run();
