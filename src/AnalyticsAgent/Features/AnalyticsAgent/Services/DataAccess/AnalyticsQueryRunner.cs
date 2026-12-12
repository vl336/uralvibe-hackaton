using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class AnalyticsQueryRunner(
    IAnalyticsAccessProvider accessProvider,
    SqlQueryExecutor executor,
    IOptions<DatabaseConfig> config) : IAnalyticsQueryRunner
{
    public async Task<QueryDataSet> ExecuteAsync(string sourceId, string planJson, CancellationToken cancellationToken)
    {
        if (!string.Equals(sourceId, config.Value.SourceId, StringComparison.Ordinal))
        {
            throw new AgentException("Источник сохранённого запроса недоступен.", 403);
        }

        var access = await accessProvider.GetAsync(cancellationToken);
        var plan = ReadPlan(planJson);
        var result = await executor.ExecuteAsync(plan, access, cancellationToken);
        return result.DataSet ?? throw new AgentException(result.Clarification?.Question ?? "Не удалось обновить отчёт. Повторите исходный вопрос.", 409);
    }

    private static AnalyticsPlan ReadPlan(string value)
    {
        const string message = "У отчёта нет совместимого плана. Создайте отчёт заново.";
        try
        {
            return JsonSerializer.Deserialize<AnalyticsPlan>(value) ?? throw new AgentException(message, 409);
        }
        catch (JsonException)
        {
            throw new AgentException(message, 409);
        }
    }
}
