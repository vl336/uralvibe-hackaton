using System.Net;
using HrAssistant.Api;
using HrAssistant.Data;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Common.Errors;
using HrAssistant.Features.Common.Validation;
using HrAssistant.Features.IdentityAccess;
using MediatR;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
var applicationDb = builder.Configuration.GetConnectionString("Application");

if (args.Contains("--migrate=true", StringComparer.OrdinalIgnoreCase))
{
    var migrationDb = builder.Configuration.GetConnectionString("ApplicationMigrations");
    if (string.IsNullOrWhiteSpace(migrationDb))
    {
        throw new InvalidOperationException("Не задано подключение ConnectionStrings:ApplicationMigrations.");
    }

    DatabaseMigrator.Migrate(migrationDb);
    return;
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<ApiErrorHandler>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ApiErrorHandler.CustomizeProblemDetails);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
        | ForwardedHeaders.XForwardedProto
        | ForwardedHeaders.XForwardedHost;
    options.ForwardLimit = 1;

    var knownProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
    foreach (var address in knownProxies)
    {
        if (!IPAddress.TryParse(address, out var proxy))
        {
            throw new InvalidOperationException("В ForwardedHeaders:KnownProxies указан некорректный IP-адрес.");
        }

        options.KnownProxies.Add(proxy);
    }
});
var webOrigins = builder.Configuration.GetSection("Identity:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("IdentityWeb", policy =>
    policy.WithOrigins(webOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddIdentityAccess();
builder.Services.AddApiFeatures(applicationDb, builder.Configuration.GetConnectionString("Redis"));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRouting();
app.UseCors("IdentityWeb");
app.UseWebSockets();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    if (!string.IsNullOrWhiteSpace(applicationDb))
    {
        DatabaseMigrator.Migrate(applicationDb);
    }

    app.MapOpenApi();
}

app.MapGet("/api/health/live", () => Results.Ok(new { status = "live" }))
    .AllowAnonymous();
app.MapGet("/api/health/ready", async (HrAssistantDbContext db, CancellationToken cancellationToken) =>
{
    try
    {
        return await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "ready" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
        throw;
    }
    catch
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();

app.MapControllers();
app.Run();

public partial class Program;
