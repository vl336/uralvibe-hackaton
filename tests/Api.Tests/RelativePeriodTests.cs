using HrAssistant.Features.AnalyticsAgent.Models;
using OpenAI.Chat;
using Xunit;

namespace Api.Tests;

public sealed partial class TypicalAnalyticsTests
{
    [Theory]
    [InlineData("шесть")]
    [InlineData("6")]
    public async Task MovementUsesLastSixMonthsWhenModelOmitsDates(string months)
    {
        var model = new ToolChoice("get_movements", Hires());
        var result = await AskPeriodAsync($"Покажи динамику найма и увольнений за последние {months} месяцев.",
            model, clock: new JanuaryClock());

        Assert.False(result.NeedsClarification);
        Assert.Contains("Текущая дата (UTC): 2026-01-13", model.SystemPrompt);
        Assert.Contains("с 2025-07-01 по 2025-12-31 включительно", model.SystemPrompt);
        Assert.Contains("2025-07-01", result.Answer);
        Assert.Contains("2025-12-31", result.Answer);
        Assert.Single(result.ExecutedSql);
    }

    [Fact]
    public async Task RedundantPeriodQuestionIsRetriedWithMonthlyGrouping()
    {
        var clarification = ChatToolCall.CreateFunctionToolCall("period", "request_clarification",
            BinaryData.FromObjectAsJson(new { question = "За какой период нужен расчёт?", options = Array.Empty<string>() }));
        var model = new ToolChoice("query_analytics", new
        {
            metric_id = "termination_count", group_by = new[] { "month" }, filters = Filters(),
            start_date = (string?)null, end_date = (string?)null, top = (int?)null
        }, clarification);
        var result = await AskPeriodAsync("Покажи динамику увольнений за последние шесть месяцев.",
            model, clock: new JanuaryClock());

        Assert.False(result.NeedsClarification);
        Assert.Equal(3, model.Calls);
        Assert.Equal(new[] { "2025-07", "2025-08", "2025-09", "2025-10", "2025-11", "2025-12" },
            Assert.Single(result.DataSets).Rows.Select(row => row["month"].GetString()));
    }

    [Fact]
    public void RelativePeriodIsInheritedOnlyWhenClarificationDoesNotReplaceIt()
    {
        var today = new DateOnly(2024, 3, 10);
        var question = "Какая текучесть за последние три месяца?";
        var clarification = "По какому подразделению рассчитать текучесть?";

        Assert.Equal(new AnalyticsPeriod(new(2023, 12, 1), new(2024, 2, 29), false),
            AnalyticsPeriod.Resolve("Вся компания", [new(question, clarification, true)], today));
        Assert.Equal(new AnalyticsPeriod(new(2024, 2, 1), new(2024, 2, 29), false),
            AnalyticsPeriod.Resolve("За последний месяц", [new(question, clarification, true)], today));
        Assert.Null(AnalyticsPeriod.Resolve("Лучше за 2023", [new(question, clarification, true)], today));
        Assert.Null(AnalyticsPeriod.Resolve("За последние 6 месяцев 2023 года", [], today));
    }

    private sealed class JanuaryClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 13, 0, 0, 0, TimeSpan.Zero);
    }
}
