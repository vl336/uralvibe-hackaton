using HrAssistant.Features.Common.Telemetry;
using HrAssistant.Infrastructure.Langfuse.Configs;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace HrAssistant.Infrastructure.Langfuse;

internal sealed class LangfuseTracing(IOptions<LangfuseConfig> configOptions, ILogger<LangfuseTracing> logger)
    : IHostedService, IDisposable
{
    private readonly LangfuseConfig config = configOptions.Value;
    private TracerProvider? provider;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!config.UseLite && string.IsNullOrWhiteSpace(config.ProjectId) && string.IsNullOrWhiteSpace(config.SecretKey))
        {
            return Task.CompletedTask;
        }

        if (!config.UseLite && (string.IsNullOrWhiteSpace(config.ProjectId) || string.IsNullOrWhiteSpace(config.SecretKey)))
        {
            logger.LogWarning("Для экспорта трасс в Langfuse укажите ProjectId и SecretKey.");
            return Task.CompletedTask;
        }

        if (!Uri.TryCreate(config.BaseUrl.TrimEnd('/') + "/api/public/otel/v1/traces", UriKind.Absolute, out var endpoint)
            || endpoint.Scheme is not ("http" or "https") || !string.IsNullOrEmpty(endpoint.UserInfo)
            || !endpoint.IsLoopback && (config.UseLite || endpoint.Scheme != "https"))
        {
            logger.LogWarning("Для Langfuse Lite укажите локальный адрес. Для удалённого Langfuse требуется HTTPS.");
            return Task.CompletedTask;
        }

        provider = Sdk.CreateTracerProviderBuilder()
            .SetResourceBuilder(ResourceBuilder.CreateEmpty().AddService(AgentTrace.SourceName))
            .AddSource(AgentTrace.SourceName)
            .AddOtlpExporter(options =>
            {
                options.Endpoint = endpoint;
                options.Protocol = OtlpExportProtocol.HttpProtobuf;
                options.Headers = config.UseLite
                    ? "x-langfuse-ingestion-version=4"
                    : $"Authorization=Bearer {config.SecretKey.Trim()}," +
                      $"langfuse-project-id={config.ProjectId.Trim()},x-langfuse-ingestion-version=4";
            })
            .Build();

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        return Task.CompletedTask;
    }

    public void Dispose() => Interlocked.Exchange(ref provider, null)?.Dispose();
}
