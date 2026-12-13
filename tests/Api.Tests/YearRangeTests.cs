using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using Microsoft.Extensions.DependencyInjection;
using OpenAI.Chat;
using Xunit;

namespace Api.Tests;

public sealed partial class TypicalAnalyticsTests
{
    [Theory]
    [InlineData("2023-2025")]
    [InlineData("2023 – 2025 гг.")]
    [InlineData("2023—2025")]
    [InlineData("с 2023 года по 2025 год")]
    public async Task MissingToolDatesUseEntireRequestedRange(string years)
    {
        var result = await AskPeriodAsync($"Сколько приёмов за {years}?", new("get_movements", Hires()));
        Assert.False(result.NeedsClarification);
        Assert.Empty(result.ClarificationOptions);
        Assert.Contains("2023-01-01", result.Answer);
        Assert.Contains("2025-12-31", result.Answer);
        Assert.Equal(3112, Assert.Single(Assert.Single(result.DataSets).Rows)["hire_count"].GetInt32());
    }

    [Fact]
    public async Task AskingForOneYearInsteadOfCalculatingIsCorrectedWithinTheSameTurn()
    {
        var mistaken = ChatToolCall.CreateFunctionToolCall("years", "request_clarification", BinaryData.FromObjectAsJson(new
        {
            question = "Выберите один вариант", options = new[] { "2023", "2024", "2025" }
        }));
        var model = new ToolChoice("get_movements", Hires(), mistaken);
        var result = await AskPeriodAsync("Сколько было приёмов за 2023-2025?", model);
        Assert.Equal(2, model.Calls);
        Assert.False(result.NeedsClarification);
        Assert.Single(result.ExecutedSql);
        Assert.Contains("3112", result.Answer);
    }

    [Fact]
    public async Task WorkforceShowsEachYearEndWhileVacanciesUseTheWholePeriod()
    {
        var workforce = await AskPeriodAsync("Численность за 2023–2025", new("get_workforce", Workforce()));
        var data = Assert.Single(workforce.DataSets);
        Assert.Equal(["2023", "2024", "2025"], data.Rows.Select(row => row["year"].GetString()));
        Assert.Equal([5967, 6141, 6265], data.Rows.Select(row => row["headcount"].GetInt32()));

        var vacancies = await AskPeriodAsync("Закрытые вакансии за 2023–2025", new("get_vacancies", new
        {
            measure = "ClosedVacancyCount", filters = Filters(), by_enterprise = false,
            start = (string?)null, end = "2025-12-31", presentation = "Auto"
        }));
        Assert.Equal(977, Assert.Single(Assert.Single(vacancies.DataSets).Rows)["closed_vacancy_count"].GetInt32());
    }

    [Fact]
    public async Task TurnoverKeepsRangeWhileClarifyingScope()
    {
        const string question = "Какая текучесть за 2023-2025?";
        static ToolChoice Turnover(bool company) => new("get_turnover", new
        {
            filters = Filters(), whole_company = company, start = (string?)null, end = (string?)null, presentation = "Auto"
        });
        var prompt = await AskPeriodAsync(question, Turnover(false));
        Assert.True(prompt.NeedsClarification);
        Assert.Equal("Вся компания", Assert.Single(prompt.ClarificationOptions));
        Assert.Empty(prompt.ExecutedSql);

        var result = await AskPeriodAsync("Вся компания", Turnover(true), [new(question, prompt.Answer, true)]);
        Assert.False(result.NeedsClarification);
        Assert.Contains("2023-01-01", result.Answer);
        Assert.Contains("2025-12-31", result.Answer);
        Assert.Single(result.ExecutedSql);
    }

    [Fact]
    public async Task GeneralToolUsesRangeForGroupedEvents()
    {
        var model = new ToolChoice("query_analytics", new
        {
            metric_id = "hire_count", group_by = new[] { "year" }, filters = Filters(),
            start_date = (string?)null, end_date = (string?)null, top = (int?)null
        });
        var result = await AskPeriodAsync("Приёмы по годам за 2023-2025", model);
        var data = Assert.Single(result.DataSets);
        Assert.Equal([1015, 1095, 1002], data.Rows.Select(row => row["hire_count"].GetInt32()));
    }

    [Fact]
    public async Task OtherClarificationsStillReachUserAndOldRangesDoNotLeak()
    {
        var result = await AskPeriodAsync("За 2023-2025", new("request_clarification", new
        {
            question = "Какой показатель посчитать?", options = new[] { "Приёмы", "Увольнения" }
        }));
        Assert.True(result.NeedsClarification);
        Assert.Equal(["Приёмы", "Увольнения"], result.ClarificationOptions);
        var today = new DateOnly(2026, 1, 13);
        Assert.Null(AnalyticsPeriod.Resolve("Покажи приёмы", [new("За 2023-2025", "Готово")], today));
        Assert.Null(AnalyticsPeriod.Resolve("Лучше за 2024", [new("За 2023-2025", result.Answer, true)], today));
        Assert.Null(AnalyticsPeriod.Resolve("С 01.07.2023 по 31.12.2025", [], today));
        Assert.Null(AnalyticsPeriod.Resolve("Сравни 2022–2023 и 2024–2025", [], today));
    }

    private static object Hires() => new
    {
        measure = "HireCount", filters = Filters(), start = (string?)null, end = (string?)null, presentation = "Auto"
    };

    private static async Task<AiAgentResult> AskPeriodAsync(
        string question, ToolChoice model, ConversationTurn[]? history = null, TimeProvider? clock = null)
    {
        using var provider = Container(model, clock: clock);
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAiAgent>().AskAsync(question, history ?? [], default);
    }
}
