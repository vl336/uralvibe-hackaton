using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.Common.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class TypicalAnalyticsTests
{
    [Fact]
    public async Task ClarificationToolOffersCleanChoicesInOneRound()
    {
        var model = new ToolChoice("request_clarification", new
        {
            question = "  Какой период сравнить? ",
            options = new string?[] { " За год ", "за год", null, "", "За квартал", "пункт\nдва", new('а', 121) }
        });
        using var provider = Container(model);
        var registry = provider.GetRequiredService<ToolRegistry>();
        var tool = registry.Find("request_clarification", new ToolExecutionContext(AnalyticsAccess.Company));
        Assert.NotNull(tool);
        var schema = tool.Function.JsonSchema;
        Assert.Contains("options", schema.GetProperty("required").EnumerateArray().Select(p => p.GetString()));
        var itemType = schema.GetProperty("properties").GetProperty("options").GetProperty("items").GetProperty("type");
        Assert.True(itemType.ValueKind == JsonValueKind.String
            ? itemType.GetString() == "string"
            : itemType.EnumerateArray().Any(type => type.GetString() == "string"));

        using var scope = provider.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAiAgent>().AskAsync("Сравни найм", [], default);
        Assert.True(result.NeedsClarification);
        Assert.Equal("Какой период сравнить?", result.Answer);
        Assert.Equal(["За год", "За квартал"], result.ClarificationOptions);
        Assert.Empty(result.ExecutedSql);
        Assert.Equal(1, model.Calls);
    }

    [Fact]
    public async Task ClarificationWithoutOptionsStillAllowsFreeText()
    {
        var result = await AskToolAsync("request_clarification", new { question = "Какая должность?" });
        Assert.True(result.NeedsClarification);
        Assert.Empty(result.ClarificationOptions);
    }

    [Fact]
    public async Task ClarificationOptionsAreLimitedAndKeepTheirOrder()
    {
        var choices = Enumerable.Range(1, 10).Select(n => $"Вариант {n}").ToArray();
        var result = await AskToolAsync("request_clarification", new { question = "Какой вариант?", options = choices });
        Assert.Equal(choices.Take(6), result.ClarificationOptions);
    }

    [Fact]
    public async Task AmbiguousDepartmentOnlyOffersEnterprisesInScope()
    {
        var (_, args, _) = CallFor("Q29");
        var full = await AskToolAsync("get_workforce", args);
        Assert.Equal(5, full.ClarificationOptions.Count);

        var limited = new AnalyticsAccess(false, [new(102, true), new(195, true)]);
        var result = await AskToolAsync("get_workforce", args, limited);
        Assert.True(result.NeedsClarification);
        Assert.Equal(["Сибирский металлургический комбинат", "Тагильский металлургический комбинат"],
            result.ClarificationOptions);
        Assert.Empty(result.ExecutedSql);

        var resolved = await AskToolAsync("get_workforce",
            Workforce(Filters(("Shop", "Управление по персоналу"), ("Enterprise", result.ClarificationOptions[1]))), limited);
        Assert.False(resolved.NeedsClarification);
        Assert.Empty(resolved.ClarificationOptions);
        Assert.Single(resolved.ExecutedSql);
    }

    [Fact]
    public async Task TurnoverClarifiesOnlyMissingParameters()
    {
        var (_, args, _) = CallFor("Q30");
        var both = await AskToolAsync("get_turnover", args);
        Assert.NotEmpty(both.ClarificationOptions);
        Assert.All(both.ClarificationOptions, text => Assert.StartsWith("Вся компания за ", text));

        var period = await AskToolAsync("get_turnover", new
        {
            filters = Filters(("Enterprise", "ТМК")), whole_company = false,
            start = (string?)null, end = (string?)null, presentation = "Auto"
        });
        Assert.Equal("За какой период нужен расчёт?", period.Answer);
        Assert.All(period.ClarificationOptions, text => Assert.StartsWith("За ", text));

        var scope = await AskToolAsync("get_turnover", new
        {
            filters = Filters(), whole_company = false, start = "2025-01-01", end = "2025-12-31", presentation = "Auto"
        });
        Assert.Equal("Вся компания", Assert.Single(scope.ClarificationOptions));
    }

    private static async Task<AiAgentResult> AskToolAsync(string name, object args, AnalyticsAccess? access = null)
    {
        using var provider = Container(new ToolChoice(name, args), access);
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAiAgent>().AskAsync("Вопрос", [], default);
    }
}
