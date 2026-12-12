using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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
        using var owner = ReportClient(userAId);
        var draft = await GenerateDraftAsync(owner);
        var resultId = draft.GetProperty("resultId").GetString();
        var reportId = draft.GetProperty("reportId").GetString();

        using var other = ReportClient(userBId);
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

        using var retry = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        var existing = await retry.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(existing);
        Assert.Equal(report.Id, existing.Id);
        Assert.Equal(report.Title, existing.Title);
        Assert.Equal(report.Version, existing.Version);
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);

        using var refresh = await owner.PostAsync($"/api/reports/{report.Id}/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        Assert.Equal(1, factory.FakeQueryRunner.CallCount);
    }

    [Fact]
    public async Task SaveResult_UsesSuggestedTitleOrFallback()
    {
        using var owner = ReportClient(userAId);
        var draft = await GenerateDraftAsync(owner);
        var resultId = draft.GetProperty("resultId").GetString();
        using var saved = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        Assert.Equal("Численность ТМК за 2025 год", (await saved.Content.ReadFromJsonAsync<ReportResponse>())?.Title);

        var older = await GenerateDraftAsync(owner);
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
        using var owner = ReportClient(userAId);
        var question = await PostChatAndReadCompletedAsync(owner, new { question = "Сколько сотрудников?" });
        using var result = await owner.PostAsJsonAsync("/api/reports", new { resultId = question.GetProperty("resultId").GetString() });
        Assert.Equal(HttpStatusCode.Conflict, result.StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        Assert.False(await db.Reports.AnyAsync());
    }

    private HttpClient ReportClient(Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userId));
        return client;
    }

    private static async Task<JsonElement> GenerateDraftAsync(HttpClient owner)
    {
        var first = await PostChatAndReadCompletedAsync(owner, new { question = "Численность ТМК" });
        return await PostChatAndReadCompletedAsync(owner, new
        {
            question = "За 2025 год по месяцам",
            conversationId = first.GetProperty("conversationId").GetGuid()
        });
    }
}
