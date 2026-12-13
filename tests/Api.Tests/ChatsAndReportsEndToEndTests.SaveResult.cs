using System.Net;
using System.Net.Http.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Reports.DTOs.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task SaveResult_PreservesSnapshotAndTemplateOnRetry()
    {
        using var owner = CreateAccessClient(userAId);
        var draft = await CompleteChartAsync(owner);
        var resultId = draft.GetProperty("resultId").GetString();
        var reportId = draft.GetProperty("reportId").GetString();

        using var other = CreateAccessClient(userBId);
        using var foreign = await other.PostAsJsonAsync("/api/reports", new { resultId });
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);

        using var saved = await owner.PostAsJsonAsync("/api/reports", new { resultId, title = " Мой отчёт " });
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        var report = await saved.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);
        Assert.Equal(reportId, report.Id);
        Assert.Equal("Мой отчёт", report.Title);
        Assert.Equal("saved", report.Status);
        Assert.Equal($"/workspace?reportId={report.Id}", report.ShareUrl);
        Assert.NotNull(report.CurrentSnapshot);
        Assert.Equal(1240, Assert.Single(report.CurrentSnapshot.Rows)["headcount"].GetInt32());

        Assert.False(report.IsFavorite);
        using var favorite = await owner.PutAsync($"/api/reports/{report.Id}/favorite", null);
        favorite.EnsureSuccessStatusCode();
        using var retry = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        var existing = await retry.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(existing);
        Assert.True(existing.IsFavorite);
        Assert.Equal(report.Id, existing.Id);
        Assert.Equal(report.Title, existing.Title);
        Assert.Equal(report.Version, existing.Version);
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);

        using var refresh = await owner.PostAsync($"/api/reports/{report.Id}/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        Assert.Equal(1, factory.FakeQueryRunner.CallCount);
    }

    [Fact]
    public async Task SaveResult_RespectsCurrentSqlVisibilityAndKeepsTheRefreshPlanPrivate()
    {
        const string plan = """{"metric":"private_refresh_plan"}""";
        factory.FakeAgent.RefreshPlan = plan;
        using var owner = CreateAccessClient(userAId);
        var draft = await CompleteChartAsync(owner);
        var id = draft.GetProperty("resultId").GetString();
        using var hr = await owner.PostAsJsonAsync("/api/reports", new { resultId = id });
        hr.EnsureSuccessStatusCode();
        var report = await hr.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);
        Assert.Equal(draft.GetProperty("executedSql")[1].GetString(), report.ExecutedSql);
        Assert.DoesNotContain("private_refresh_plan", await hr.Content.ReadAsStringAsync());

        await AssignManagerScopeAsync(userAId, 101);
        using var old = await owner.PostAsJsonAsync("/api/reports", new { resultId = id });
        Assert.Equal(HttpStatusCode.NotFound, old.StatusCode);
        var current = await CompleteChartAsync(owner);
        using var manager = await owner.PostAsJsonAsync("/api/reports",
            new { resultId = current.GetProperty("resultId").GetString() });
        manager.EnsureSuccessStatusCode();
        var saved = await manager.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(saved);
        Assert.Null(saved.ExecutedSql);
        Assert.NotNull(saved.CurrentSnapshot);
        Assert.Null(saved.CurrentSnapshot.ExecutedSql);
        Assert.DoesNotContain("private_refresh_plan", await manager.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SaveResult_UsesSuggestedTitleOrFallback()
    {
        using var owner = CreateAccessClient(userAId);
        var draft = await CompleteChartAsync(owner);
        var resultId = draft.GetProperty("resultId").GetString();
        using var saved = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        Assert.Equal("Численность ТМК", (await saved.Content.ReadFromJsonAsync<ReportResponse>())?.Title);

        var older = await CompleteChartAsync(owner);
        var olderResultId = older.GetProperty("resultId").GetString();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var result = await db.AnalyticsResults.SingleAsync(r => r.Id == olderResultId);
        result.SuggestedReportTitle = null;
        await db.SaveChangesAsync();

        using var fallback = await owner.PostAsJsonAsync("/api/reports", new { resultId = olderResultId });
        Assert.Equal("Новый отчёт", (await fallback.Content.ReadFromJsonAsync<ReportResponse>())?.Title);
    }

    [Fact]
    public async Task SaveResult_RejectsClarificationWithoutCreatingEmptyReport()
    {
        using var owner = CreateAccessClient(userAId);
        var question = await PostChatAndReadCompletedAsync(owner, new { question = "Сколько сотрудников?" });
        using var result = await owner.PostAsJsonAsync("/api/reports", new { resultId = question.GetProperty("resultId").GetString() });
        Assert.Equal(HttpStatusCode.Conflict, result.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        Assert.False(await db.Reports.AnyAsync());
    }

    [Fact]
    public async Task UpdateReport_AppliesNewDraftResultAndDeletesSourceDraft()
    {
        using var owner = CreateAccessClient(userAId);
        var firstDraft = await CompleteChartAsync(owner);
        var firstResultId = firstDraft.GetProperty("resultId").GetString();

        using var created = await owner.PostAsJsonAsync("/api/reports", new { resultId = firstResultId, title = "Базовый отчёт" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var report = await created.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);

        var secondDraft = await CompleteChartAsync(owner);
        var secondResultId = secondDraft.GetProperty("resultId").GetString();
        var secondDraftReportId = secondDraft.GetProperty("reportId").GetString();

        using var updatedResp = await owner.PatchAsJsonAsync($"/api/reports/{report.Id}", new
        {
            resultId = secondResultId,
            viewMode = "table",
            version = report.Version
        });
        Assert.Equal(HttpStatusCode.OK, updatedResp.StatusCode);
        var updated = await updatedResp.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(updated);
        Assert.Equal(report.Id, updated.Id);
        Assert.Equal(report.Version + 1, updated.Version);
        Assert.Equal("table", updated.ViewMode);
        Assert.NotNull(updated.CurrentSnapshot);
        Assert.Equal(2, updated.CurrentSnapshot.SnapshotNo);

        using var deletedDraft = await owner.GetAsync($"/api/reports/{secondDraftReportId}");
        Assert.Equal(HttpStatusCode.NotFound, deletedDraft.StatusCode);

        using var refresh = await owner.PostAsync($"/api/reports/{report.Id}/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    [Fact]
    public async Task UpdateReport_WithSameResultId_IsIdempotent()
    {
        using var owner = CreateAccessClient(userAId);
        var draft = await CompleteChartAsync(owner);
        var resultId = draft.GetProperty("resultId").GetString();

        using var created = await owner.PostAsJsonAsync("/api/reports", new { resultId, title = "Идемпотентный отчёт" });
        created.EnsureSuccessStatusCode();
        var report = await created.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);

        using var updatedResp = await owner.PatchAsJsonAsync($"/api/reports/{report.Id}", new
        {
            resultId,
            version = report.Version
        });
        Assert.Equal(HttpStatusCode.OK, updatedResp.StatusCode);
        var updated = await updatedResp.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(updated);
        Assert.Equal(report.Version + 1, updated.Version);
        Assert.NotNull(updated.CurrentSnapshot);
        Assert.Equal(1, updated.CurrentSnapshot.SnapshotNo);
    }

    [Fact]
    public async Task UpdateReport_RejectsMissingOrSavedResultId()
    {
        using var owner = CreateAccessClient(userAId);
        var first = await CompleteChartAsync(owner);
        var firstResultId = first.GetProperty("resultId").GetString();
        using var firstSaved = await owner.PostAsJsonAsync("/api/reports", new { resultId = firstResultId, title = "Первый" });
        firstSaved.EnsureSuccessStatusCode();
        var firstReport = await firstSaved.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(firstReport);

        var second = await CompleteChartAsync(owner);
        var secondResultId = second.GetProperty("resultId").GetString();
        using var secondSaved = await owner.PostAsJsonAsync("/api/reports", new { resultId = secondResultId, title = "Второй" });
        secondSaved.EnsureSuccessStatusCode();

        using var missingResp = await owner.PatchAsJsonAsync($"/api/reports/{firstReport.Id}", new
        {
            resultId = "res_missing",
            version = firstReport.Version
        });
        Assert.Equal(HttpStatusCode.Conflict, missingResp.StatusCode);

        using var savedResp = await owner.PatchAsJsonAsync($"/api/reports/{firstReport.Id}", new
        {
            resultId = secondResultId,
            version = firstReport.Version
        });
        Assert.Equal(HttpStatusCode.Conflict, savedResp.StatusCode);
    }

    [Fact]
    public async Task UpdateReport_WithResultIdWithoutViewConfig_ReplacesOldViewConfigWithDraftBaseline()
    {
        using var owner = CreateAccessClient(userAId);
        var firstDraft = await CompleteChartAsync(owner);
        var firstResultId = firstDraft.GetProperty("resultId").GetString();

        using var created = await owner.PostAsJsonAsync("/api/reports", new { resultId = firstResultId, title = "Старый отчёт" });
        created.EnsureSuccessStatusCode();
        var report = await created.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);

        using var withOldFilter = await owner.PatchAsJsonAsync($"/api/reports/{report.Id}", new
        {
            viewMode = "text",
            viewConfig = new
            {
                dataSetId = "old_ds",
                defaultTab = "text",
                visibleColumns = new[] { "old_col" },
                filters = new[] { new { column = "old_col", @operator = "eq", value = "x" } },
                sorting = Array.Empty<object>()
            },
            version = report.Version
        });
        withOldFilter.EnsureSuccessStatusCode();
        var configured = await withOldFilter.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(configured);

        var secondDraft = await CompleteChartAsync(owner);
        var secondResultId = secondDraft.GetProperty("resultId").GetString();

        using var replaced = await owner.PatchAsJsonAsync($"/api/reports/{report.Id}", new
        {
            resultId = secondResultId,
            version = configured.Version
        });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);

        using var fetchedResp = await owner.GetAsync($"/api/reports/{report.Id}");
        fetchedResp.EnsureSuccessStatusCode();
        var fetched = await fetchedResp.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(fetched);
        Assert.Equal("chart", fetched.ViewMode);
        Assert.NotNull(fetched.ViewConfig);
        Assert.NotEqual("old_ds", fetched.ViewConfig.DataSetId);
        Assert.DoesNotContain("old_col", fetched.ViewConfig.VisibleColumns);
        Assert.Empty(fetched.ViewConfig.Filters);
    }

    [Fact]
    public async Task UpdateReport_SavesTextViewAndPreservesMultipleFilters()
    {
        using var owner = CreateAccessClient(userAId);
        var draft = await CompleteChartAsync(owner);
        var resultId = draft.GetProperty("resultId").GetString();

        using var created = await owner.PostAsJsonAsync("/api/reports", new { resultId, title = "Фильтры" });
        created.EnsureSuccessStatusCode();
        var report = await created.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);

        using var updatedResp = await owner.PatchAsJsonAsync($"/api/reports/{report.Id}", new
        {
            viewMode = "text",
            viewConfig = new
            {
                dataSetId = report.ViewConfig?.DataSetId ?? "ds_1",
                defaultTab = "text",
                visibleColumns = new[] { "department", "headcount" },
                filters = new object[]
                {
                    new { column = "department", @operator = "eq", value = "IT" },
                    new { column = "headcount", @operator = "gt", value = 10 }
                },
                sorting = Array.Empty<object>()
            },
            version = report.Version
        });
        Assert.Equal(HttpStatusCode.OK, updatedResp.StatusCode);

        using var fetchedResp = await owner.GetAsync($"/api/reports/{report.Id}");
        fetchedResp.EnsureSuccessStatusCode();
        var fetched = await fetchedResp.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(fetched);
        Assert.Equal("text", fetched.ViewMode);
        Assert.NotNull(fetched.ViewConfig);
        Assert.Equal(2, fetched.ViewConfig.Filters.Count);
        Assert.Equal("eq", fetched.ViewConfig.Filters[0].Operator);
        Assert.Equal("gt", fetched.ViewConfig.Filters[1].Operator);
    }
}
