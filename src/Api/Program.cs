using HrAssistant.Api;
using HrAssistant.Data;
using HrAssistant.Features.Common.Errors;
using HrAssistant.Features.Common.Validation;
using HrAssistant.Features.IdentityAccess;
using MediatR;

var builder = WebApplication.CreateBuilder(args);
var applicationDb = builder.Configuration.GetConnectionString("Application");

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<ApiErrorHandler>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ApiErrorHandler.CustomizeProblemDetails);
var webOrigins = builder.Configuration.GetSection("Identity:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("IdentityWeb", policy =>
    policy.WithOrigins(webOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddIdentityAccess();
builder.Services.AddApiFeatures(applicationDb);
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRouting();
app.UseCors("IdentityWeb");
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

app.MapControllers();
app.Run();

public partial class Program;
