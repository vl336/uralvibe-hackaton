using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Common.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task DashboardLibrary_SeparatesConversationsOfSameOwner()
    {
        using var owner = CreateAccessClient(userAId);
        var first = await CompleteChartGridAsync(owner);
        var second = await CompleteChartGridAsync(owner);
        foreach (var answer in new[] { first, second })
        {
            var conversationId = answer.GetProperty("conversationId").GetGuid();
            var resultId = answer.GetProperty("resultId").GetString();
            var sources = await owner.GetFromJsonAsync<DashboardSource[]>($"/api/dashboards/library/{conversationId}");
            Assert.NotNull(sources);
            Assert.NotEmpty(sources);
            Assert.All(sources, source => Assert.Equal(resultId, source.ResultId));
        }
    }

    [Fact]
    public async Task DashboardLibrary_CombinesAnswersAndKeepsDataWhenReportIsReplaced()
    {
        using var owner = CreateAccessClient(userAId);
        var first = await CompleteChartAsync(owner);
        factory.FakeAgent.IncludeAdditionalCharts = true;
        var second = await AskAsync(owner, "Сравни с производством", first);
        var path = $"/api/dashboards/library/{first.GetProperty("conversationId").GetGuid()}";
        var json = await owner.GetStringAsync(path);
        Assert.DoesNotContain("private_department_plan", json);
        Assert.DoesNotContain("SELECT", json);
        Assert.DoesNotContain("Уточните период", json);
        var sources = JsonSerializer.Deserialize<DashboardSource[]>(json, JsonSerializerOptions.Web);
        Assert.NotNull(sources);
        Assert.Distinct(sources.Select(source => source.Id));
        Assert.Equal(4, sources.Count(source => source.Kind == "chart"));
        Assert.Equal(4, sources.Count(source => source.Kind == "table"));
        Assert.Equal(2, sources.Count(source => source.Kind == "text"));
        Assert.All(sources.Where(source => source.Kind == "text"), source =>
            Assert.Equal("Численность ТМК в январе 2025 года составила 1240 чел.", source.Text));
        var original = sources.Where(source => source.ResultId == first.GetProperty("resultId").GetString()).ToArray();
        Assert.Contains(original, source => source.Kind == "kpi" && source.Value == "1240" && source.Unit == "чел.");
        Assert.Contains(original, source => source.Kind == "table" && source.Columns is ["cnt"]);

        using var save = await owner.PostAsJsonAsync("/api/reports", new { resultId = first.GetProperty("resultId") });
        save.EnsureSuccessStatusCode();
        using var replace = await owner.PatchAsJsonAsync($"/api/reports/{first.GetProperty("reportId").GetString()}",
            new { resultId = second.GetProperty("resultId"), viewConfig = GridConfig(ChartIds(second.GetProperty("charts"))) });
        replace.EnsureSuccessStatusCode();
        var reopened = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.True(JsonElement.DeepEquals(JsonSerializer.Deserialize<JsonElement>(json), reopened));
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);
    }

    [Fact]
    public async Task DashboardLibrary_SavesTextMarkdownAndMetricsWithoutCharts()
    {
        await using var app = new TestWebApplicationFactory(sqliteConnection, "Production");
        await using var chartless = app.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IAiAgent>(new ChartlessAgent())));
        using var owner = chartless.CreateClient();
        owner.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        var first = await AskAsync(owner, "Сравни численность отделов в таблице");
        var second = await AskAsync(owner, "Сколько сотрудников в производстве?", first);

        var path = $"/api/dashboards/library/{first.GetProperty("conversationId").GetGuid()}";
        var sources = await owner.GetFromJsonAsync<DashboardSource[]>(path);
        Assert.NotNull(sources);
        Assert.DoesNotContain(sources, source => source.Kind == "chart");
        var before = sources.Where(source => source.ResultId == first.GetProperty("resultId").GetString());
        Assert.All(before, source => Assert.False(source.CanRefresh));
        Assert.Equal("В производстве больше сотрудников.", Assert.Single(before, s => s.Kind == "text").Text);
        var table = Assert.Single(before, s => s.Kind == "table");
        Assert.NotNull(table.Rows);
        Assert.Equal("18", table.Rows[1]["Численность"].GetString());
        var after = sources.Where(source => source.ResultId == second.GetProperty("resultId").GetString());
        Assert.All(after, source => Assert.Equal(source.Kind is "kpi" or "table", source.CanRefresh));
        Assert.Equal("42", Assert.Single(after, s => s.Kind == "kpi").Value);
        Assert.Equal("В производстве 42 сотрудника.", Assert.Single(after, s => s.Kind == "text").Text);
        Assert.Single(after, s => s.Kind == "table");
    }

    [Fact]
    public async Task DashboardLibrary_RejectsOtherOwnerAndChangedScope()
    {
        using var owner = CreateAccessClient(userAId);
        using var other = CreateAccessClient(userBId);
        var completed = await CompleteChartGridAsync(owner);
        var path = $"/api/dashboards/library/{completed.GetProperty("conversationId").GetGuid()}";
        using var foreign = await other.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);

        await AssignManagerScopeAsync(userAId, 123);
        using var previousScope = await owner.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, previousScope.StatusCode);
    }

    private sealed class ChartlessAgent : IAiAgent
    {
        public Task<AiAgentResult> AskAsync(
            string question, IReadOnlyList<ConversationTurn> history, CancellationToken cancellationToken) =>
            Task.FromResult(question.StartsWith("Сравни", StringComparison.Ordinal)
                ? new AiAgentResult("""
                    В производстве больше сотрудников.

                    | Отдел | Численность |
                    |:------|------------:|
                    | Производство | 42 |
                    | Снабжение | 18 |
                    """, false, "fake", [])
                : new AiAgentResult("В производстве 42 сотрудника.", false, "fake", [DepartmentDataSet(42)]));

        public async IAsyncEnumerable<AgentStreamEvent> StreamAsync(
            string question, IReadOnlyList<ConversationTurn> history, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return new AgentStreamCompleted(await AskAsync(question, history, cancellationToken));
        }
    }
}
