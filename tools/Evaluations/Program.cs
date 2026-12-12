using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using DotNetEnv;
using DotNetEnv.Configuration;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Evaluations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

Console.OutputEncoding = new UTF8Encoding(false);
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory
});
builder.Configuration
    .AddUserSecrets<Program>(optional: true)
    .AddDotNetEnv(Path.Combine(AppContext.BaseDirectory, ".env"), new LoadOptions(setEnvVars: false, onlyExactPath: false))
    .AddEnvironmentVariables();
builder.Logging.ClearProviders().AddSimpleConsole(options => options.SingleLine = true);
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Warning);
builder.Services.Configure<ConsoleLoggerOptions>(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse").AddEvaluations();

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
};

using var host = builder.Build();
var runner = host.Services.GetRequiredService<IEvaluationRunner>();
if (args is ["--list"])
{
    Console.WriteLine(JsonSerializer.Serialize(runner.ListQuestions(), json));
    return 0;
}

await host.StartAsync();
var stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
try
{
    var report = await runner.RunAsync(args, stopping);
    Console.WriteLine(JsonSerializer.Serialize(report, json));
    return report.Passed == report.Total ? 0 : 1;
}
catch (ArgumentException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 2;
}
catch (OperationCanceledException) when (stopping.IsCancellationRequested)
{
    return 130;
}
finally
{
    await host.StopAsync();
}
