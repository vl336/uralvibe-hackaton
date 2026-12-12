using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent.Tools;

internal sealed class GetSchemaTool(DbSchemaReader schemaReader, IOptions<DatabaseConfig> configOptions)
{
    private readonly DatabaseConfig config = configOptions.Value;

    public async Task<ToolExecutionResult> ExecuteAsync(
        ToolExecutionContext context,
        CancellationToken cancellationToken)
    {
        var schema = context.Schema ??= await schemaReader.ReadAsync(cancellationToken);
        var description = DbSchemaFormatter.Format(schema, config.MaxSchemaCharacters);
        return new ToolExecutionResult(new { schema = description });
    }
}
