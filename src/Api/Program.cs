using HrAssistant.Api;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Common.Errors;
using HrAssistant.Features.Common.Validation;
using HrAssistant.Features.IdentityAccess;
using MediatR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<ApiErrorHandler>();
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ApiErrorHandler.CustomizeProblemDetails);
var webOrigins = builder.Configuration.GetSection("Identity:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("IdentityWeb", policy =>
    policy.WithOrigins(webOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddDbContext<HrAssistantDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("ApplicationDatabase"))
        .UseSnakeCaseNamingConvention());
builder.Services.AddIdentityAccess();
builder.Services.AddApiFeatures();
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
    app.MapOpenApi();
}

app.MapControllers();
app.Run();
