using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.DTOs.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task ChartGrid_RefreshesEachDataSetOnceAndPreservesLayout()
    {
        using var owner = CreateAccessClient(userAId);
        var completed = await CompleteChartGridAsync(owner);
        var charts = completed.GetProperty("charts");
        var ids = ChartIds(charts);
        Assert.Equal(3, ids.Length);
        Assert.Distinct(ids);
        AssertGridData(charts, 1240, 42);

        var path = $"/api/reports/{completed.GetProperty("reportId").GetString()}";
        var draft = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(ids, draft.GetProperty("viewConfig").GetProperty("chartOrder").Deserialize<string[]>());
        Assert.Equal(ids[2], Assert.Single(draft.GetProperty("viewConfig").GetProperty("fullWidthChartIds").EnumerateArray()).GetString());
        Assert.True(JsonElement.DeepEquals(charts, draft.GetProperty("currentSnapshot").GetProperty("charts")));

        string[] order = [ids[2], ids[0], ids[1]];
        string[] fullWidth = [ids[1]];
        var viewConfig = GridConfig(order, fullWidth) with
        {
            ChartViews = new Dictionary<string, string> { [ids[0]] = "area", [ids[1]] = "horizontal-bar" }
        };
        using var save = await owner.PatchAsJsonAsync(path, new { viewConfig, version = 1 });
        save.EnsureSuccessStatusCode();
        var saved = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal("saved", saved.GetProperty("status").GetString());
        Assert.Equal(completed.GetProperty("conversationId").GetGuid(), saved.GetProperty("conversationId").GetGuid());
        var sql = saved.GetProperty("currentSnapshot").GetProperty("executedSql").GetString();
        Assert.Equal(saved.GetProperty("executedSql").GetString(), sql);
        Assert.Equal(2, sql?.Split(";\n\n").Length);
        Assert.Contains("SELECT rep_dt", sql);
        Assert.Contains("SELECT department", sql);
        Assert.DoesNotContain(DepartmentPlan, sql);
        Assert.Equal(order, saved.GetProperty("viewConfig").GetProperty("chartOrder").Deserialize<string[]>());
        Assert.Equal(fullWidth, saved.GetProperty("viewConfig").GetProperty("fullWidthChartIds").Deserialize<string[]>());
        Assert.True(JsonElement.DeepEquals(charts, saved.GetProperty("currentSnapshot").GetProperty("charts")));
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);

        using var refresh = await owner.PostAsync($"{path}/refresh", null);
        refresh.EnsureSuccessStatusCode();
        Assert.Equal(2, factory.FakeQueryRunner.CallCount);
        var snapshot = await refresh.Content.ReadFromJsonAsync<JsonElement>();
        var refreshedSql = snapshot.GetProperty("executedSql").GetString();
        Assert.Contains("SELECT department", refreshedSql);
        Assert.Equal(2, refreshedSql?.Split(";\n\n").Length);
        var refreshed = snapshot.GetProperty("charts");
        Assert.Equal(ids, ChartIds(refreshed));
        AssertGridData(refreshed, 1255, 48);

        var reopened = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(order, reopened.GetProperty("viewConfig").GetProperty("chartOrder").Deserialize<string[]>());
        Assert.Equal(fullWidth, reopened.GetProperty("viewConfig").GetProperty("fullWidthChartIds").Deserialize<string[]>());
        Assert.Equal("area", reopened.GetProperty("viewConfig").GetProperty("chartViews").GetProperty(ids[0]).GetString());
        Assert.Equal("horizontal-bar", reopened.GetProperty("viewConfig").GetProperty("chartViews").GetProperty(ids[1]).GetString());
        Assert.True(JsonElement.DeepEquals(refreshed, reopened.GetProperty("currentSnapshot").GetProperty("charts")));
        Assert.DoesNotContain("private_department_plan", reopened.GetRawText());
        var history = await owner.GetFromJsonAsync<JsonElement>($"{path}/snapshots");
        Assert.True(JsonElement.DeepEquals(charts, history[1].GetProperty("charts")));
    }

    [Fact]
    public async Task ChartGrid_RejectsInvalidLayoutWithoutSavingDraft()
    {
        using var owner = CreateAccessClient(userAId);
        var completed = await CompleteChartGridAsync(owner);
        var path = $"/api/reports/{completed.GetProperty("reportId").GetString()}";
        var ids = ChartIds(completed.GetProperty("charts"));
        var other = await AskAsync(owner, "Покажи численность по филиалам");
        var foreignId = ChartIds(other.GetProperty("charts"))[0];
        Assert.DoesNotContain(foreignId, ids);
        ReportViewConfig[] invalidConfigs =
        [
            GridConfig([ids[0], ids[0], ids[2]]),
            GridConfig([ids[0], ids[1], foreignId]),
            GridConfig([ids[0], ids[1]]),
            GridConfig(ids, [ids[0], ids[0]]),
            GridConfig(ids, [foreignId]),
            GridConfig(ids) with { ChartViews = new Dictionary<string, string> { [foreignId] = "line" } },
            GridConfig(ids) with { ChartViews = new Dictionary<string, string> { [ids[0]] = "unknown" } }
        ];

        foreach (var viewConfig in invalidConfigs)
        {
            using var save = await owner.PatchAsJsonAsync(path, new { viewConfig, version = 1 });
            Assert.Equal(HttpStatusCode.BadRequest, save.StatusCode);
        }

        var draft = await owner.GetFromJsonAsync<ReportResponse>(path);
        Assert.NotNull(draft);
        Assert.Equal("draft", draft.Status);
        Assert.Equal(1, draft.Version);
    }

    [Fact]
    public async Task ChartGrid_ReplacesSingleChartAndKeepsWholeSnapshotWhenSecondaryRefreshFails()
    {
        using var owner = CreateAccessClient(userAId);
        var original = await CompleteChartAsync(owner);
        var path = $"/api/reports/{original.GetProperty("reportId").GetString()}";
        using var save = await owner.PostAsJsonAsync("/api/reports", new { resultId = original.GetProperty("resultId") });
        save.EnsureSuccessStatusCode();

        var next = await CompleteChartGridAsync(owner);
        var charts = next.GetProperty("charts");
        var order = ChartIds(charts).Reverse().ToArray();
        using var replace = await owner.PatchAsJsonAsync(path, new
        {
            resultId = next.GetProperty("resultId"),
            viewConfig = GridConfig(order)
        });
        replace.EnsureSuccessStatusCode();

        factory.FakeQueryRunner.ReturnIncompatibleDepartments = true;
        using var failed = await owner.PostAsync($"{path}/refresh", null);
        Assert.Equal(HttpStatusCode.Conflict, failed.StatusCode);
        var report = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(order, report.GetProperty("viewConfig").GetProperty("chartOrder").Deserialize<string[]>());
        var snapshot = report.GetProperty("currentSnapshot");
        Assert.Equal(2, snapshot.GetProperty("snapshotNo").GetInt32());
        Assert.True(JsonElement.DeepEquals(charts, snapshot.GetProperty("charts")));

        factory.FakeQueryRunner.ReturnIncompatibleDepartments = false;
        using var retry = await owner.PostAsync($"{path}/refresh", null);
        retry.EnsureSuccessStatusCode();
        var refreshed = (await retry.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("charts");
        Assert.Equal(ChartIds(charts), ChartIds(refreshed));
        AssertGridData(refreshed, 1255, 48);
    }

    [Fact]
    public async Task LegacyGridRestoresSqlFromConversation()
    {
        using var owner = CreateAccessClient(userAId);
        var completed = await CompleteChartGridAsync(owner);
        var id = completed.GetProperty("reportId").GetString();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var snapshot = await db.ReportSnapshots.SingleAsync(item => item.ReportId == id);
            snapshot.Sql = Assert.IsType<string>(completed.GetProperty("executedSql")[1].GetString());
            await db.SaveChangesAsync();
        }

        var restored = await owner.GetFromJsonAsync<ReportResponse>($"/api/reports/{id}");
        Assert.NotNull(restored);
        Assert.Equal(restored.ExecutedSql, restored.CurrentSnapshot?.ExecutedSql);
        Assert.Contains("SELECT rep_dt", restored.ExecutedSql);
        Assert.Contains("SELECT department", restored.ExecutedSql);
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);
    }

    [Fact]
    public async Task ManagerRestoresChatWithoutSql()
    {
        await AssignManagerScopeAsync(userAId, 101);
        using var owner = CreateAccessClient(userAId);
        var completed = await CompleteChartGridAsync(owner);
        var path = $"/api/reports/{completed.GetProperty("reportId").GetString()}";
        var restored = await owner.GetFromJsonAsync<ReportResponse>(path);
        Assert.NotNull(restored);
        Assert.Equal(completed.GetProperty("conversationId").GetGuid(), restored.ConversationId);
        Assert.Null(restored.ExecutedSql);
        Assert.NotNull(restored.CurrentSnapshot);
        Assert.Null(restored.CurrentSnapshot.ExecutedSql);
        Assert.Equal(3, restored.CurrentSnapshot.Charts?.Count);
    }

    [Fact]
    public async Task ChartGrid_LegacySnapshotStillOpensAndRefreshesFromSingleTemplate()
    {
        using var owner = CreateAccessClient(userAId);
        var completed = await CompleteChartAsync(owner);
        var reportId = completed.GetProperty("reportId").GetString();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var report = await db.Reports.Include(r => r.Snapshots).SingleAsync(r => r.Id == reportId);
            report.ResultId = null;
            report.ViewConfig = """
                {"dataSetId":"ds_2","defaultTab":"chart","visibleColumns":["month","headcount"],"filters":[],"sorting":[]}
                """;
            Assert.Single(report.Snapshots).ChartsJson = null;
            await db.SaveChangesAsync();
        }

        var path = $"/api/reports/{reportId}";
        var old = await owner.GetFromJsonAsync<ReportResponse>(path);
        Assert.NotNull(old);
        Assert.Equal("month", old.ChartSpec?.CategoryKey);
        Assert.Null(old.ViewConfig?.ChartOrder);
        Assert.Null(old.ViewConfig?.FullWidthChartIds);
        Assert.NotNull(old.CurrentSnapshot);
        Assert.Null(old.CurrentSnapshot.Charts);
        Assert.Equal(1240, Assert.Single(old.CurrentSnapshot.Rows)["headcount"].GetInt32());
        using var refresh = await owner.PostAsync($"{path}/refresh", null);
        refresh.EnsureSuccessStatusCode();
        var snapshot = await refresh.Content.ReadFromJsonAsync<ReportSnapshotDto>();
        Assert.NotNull(snapshot);
        Assert.Equal(1255, Assert.Single(snapshot.Rows)["headcount"].GetInt32());
        Assert.Equal(1, factory.FakeQueryRunner.CallCount);
    }

    private Task<JsonElement> CompleteChartGridAsync(HttpClient owner)
    {
        factory.FakeAgent.ClarifyFirstQuestion = false;
        factory.FakeAgent.IncludeAdditionalCharts = true;
        return AskAsync(owner, "Сравни численность по месяцам и подразделениям на трёх графиках");
    }

    private static ReportViewConfig GridConfig(string[] chartOrder, string[]? fullWidthChartIds = null) =>
        new("ds_2", "chart", ["month", "headcount"], [], [], chartOrder, fullWidthChartIds);

    private static string[] ChartIds(JsonElement charts) =>
        charts.EnumerateArray().Select(chart => Assert.IsType<string>(chart.GetProperty("id").GetString())).ToArray();

    private static void AssertGridData(JsonElement charts, int headcount, int count)
    {
        Assert.Equal(new[] { "line", "bar", "area" },
            charts.EnumerateArray().Select(c => c.GetProperty("chartSpec").GetProperty("type").GetString()));
        Assert.Equal(headcount, charts[0].GetProperty("data").GetProperty("rows")[0].GetProperty("headcount").GetInt32());
        Assert.Equal(count, charts[1].GetProperty("data").GetProperty("rows")[0].GetProperty("cnt").GetInt32());
        Assert.True(JsonElement.DeepEquals(charts[0].GetProperty("data"), charts[2].GetProperty("data")));
    }

    private const string DepartmentPlan = """{"metric":"private_department_plan"}""";

    private static QueryDataSet DepartmentDataSet(int count) => new(
        "По подразделениям", ["department", "cnt"],
        [new Dictionary<string, JsonElement>
        {
            ["department"] = JsonSerializer.SerializeToElement("Производство"),
            ["cnt"] = JsonSerializer.SerializeToElement(count)
        }],
        false, "ds_1", "hr", "SELECT department, COUNT(*) AS cnt FROM d_org GROUP BY department",
        new HashSet<string> { "cnt" })
    {
        RefreshPlan = DepartmentPlan
    };

    private const string AdditionalCharts = """
        ```recharts
        {
          "dataSetId": "ds_1",
          "chartSpec": {
            "version": 1, "type": "bar", "title": "Подразделения", "categoryKey": "department",
            "series": [{ "dataKey": "cnt", "label": "Численность" }]
          }
        }
        ```

        ```recharts
        {
          "dataSetId": "ds_2",
          "chartSpec": {
            "version": 1, "type": "area", "title": "Динамика", "categoryKey": "month",
            "series": [{ "dataKey": "headcount", "label": "Численность" }]
          }
        }
        ```
        """;
}
