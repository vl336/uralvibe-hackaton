using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.Common.Contracts;
using Microsoft.Extensions.DependencyInjection;
using OpenAI.Chat;
using Xunit;

namespace Api.Tests;

public sealed partial class TypicalAnalyticsTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MultipleChartsUseTheRequestedDataSetsInOneAnswer(bool oneRound)
    {
        var instructions = ChatToolCall.CreateFunctionToolCall("instructions", "get_chart_instructions", BinaryData.FromString("{}"));
        var categories = ChatToolCall.CreateFunctionToolCall("categories", "get_workforce", BinaryData.FromObjectAsJson(
            Workforce(breakdown: "PersonnelCategory", presentation: oneRound ? "Continue" : "Chart")));
        var dynamics = ChatToolCall.CreateFunctionToolCall("dynamics", "get_workforce", BinaryData.FromObjectAsJson(
            Workforce(breakdown: "Monthly", start: "2025-01-01", end: "2025-12-31", presentation: "Continue")));
        // После инструкции первый инструмент с Chart не должен завершать многосоставной ответ.
        ChatToolCall[][] rounds = oneRound ? [[instructions, categories, dynamics]] : [[instructions], [categories], [dynamics]];
        using var provider = Container(new MultiChartModel(rounds));
        using var scope = provider.CreateScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        var result = await agent.AskAsync(
            "Покажи численность по категориям столбцами и кольцом, а динамику за 2025 год по месяцам линией.", [], default);

        var answer = ChartAnswerFormatter.Format(result.Answer, result.DataSets);
        Assert.Equal("Численность персонала", answer.SuggestedReportTitle);
        Assert.Equal(2, result.ExecutedSql.Count);
        Assert.Equal(2, result.DataSets.Count);
        Assert.Equal(new[] { ChartType.Bar, ChartType.Donut, ChartType.Line }, answer.Charts.Select(c => c.ChartSpec.Type));
        Assert.Same(result.DataSets[0], answer.Charts[0].DataSet);
        Assert.Same(result.DataSets[0], answer.Charts[1].DataSet);
        Assert.Same(result.DataSets[1], answer.Charts[2].DataSet);
    }
}

internal sealed class MultiChartModel(ChatToolCall[][] rounds) : ILlmClient
{
    private int round;
    public string Model => "scripted";

    public async IAsyncEnumerable<LlmStreamUpdate> StreamAsync(IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ChatTool> tools, ActivityContext traceContext, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        if (round < rounds.Length)
        {
            yield return new LlmTurn("", new AssistantChatMessage(rounds[round++]));
            yield break;
        }

        var results = messages.OfType<ToolChatMessage>().ToArray();
        using var instructions = JsonDocument.Parse(results[0].Content[0].Text);
        Assert.Contains("recharts", instructions.RootElement.GetProperty("instructions").GetString());
        var categories = DataSetId(results[1]);
        var dynamics = DataSetId(results[2]);
        yield return new LlmTurn($$$"""
            ```recharts
            {"dataSetId":"{{{categories}}}","suggestedReportTitle":"Численность персонала",
             "chartSpec":{"version":1,"type":"bar","orientation":"vertical","title":"Численность по категориям",
             "categoryKey":"personnel_category","series":[{"dataKey":"headcount","label":"Численность"}]}}
            ```
            ```recharts
            {"dataSetId":"{{{categories}}}",
             "chartSpec":{"version":1,"type":"donut","title":"Структура персонала",
             "categoryKey":"personnel_category","series":[{"dataKey":"headcount","label":"Численность"}]}}
            ```
            ```recharts
            {"dataSetId":"{{{dynamics}}}",
             "chartSpec":{"version":1,"type":"line","title":"Численность по месяцам",
             "categoryKey":"report_date","series":[{"dataKey":"headcount","label":"Численность"}]}}
            ```
            """);
    }

    private static string DataSetId(ToolChatMessage result)
    {
        using var document = JsonDocument.Parse(result.Content[0].Text);
        return document.RootElement.GetProperty("dataSetId").GetString() ?? throw new InvalidOperationException();
    }
}
