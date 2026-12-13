using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Reports.DTOs.Responses;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task Report_ExposesConversationOnlyToOwnerWhileChatIsAvailable()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var result = await CompleteChartAsync(owner);
        var conversationId = result.GetProperty("conversationId").GetGuid();
        var resultId = result.GetProperty("resultId").GetString();
        using var save = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        save.EnsureSuccessStatusCode();
        var reportId = result.GetProperty("reportId").GetString();
        Assert.NotNull(reportId);
        var path = $"/api/reports/{reportId}";
        await GrantViewerAsync(owner, reportId, userBId);

        var owned = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(conversationId, owned.GetProperty("conversationId").GetGuid());
        var shared = await viewer.GetFromJsonAsync<JsonElement>(path);
        Assert.False(shared.TryGetProperty("conversationId", out _));

        using var delete = await owner.DeleteAsync($"/api/analytics-agent/conversations/{conversationId}");
        delete.EnsureSuccessStatusCode();
        var afterDelete = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.False(afterDelete.TryGetProperty("conversationId", out _));
    }

    [Fact]
    public async Task ConversationArchive_OwnerCanSearchRestoreAndReadHistory()
    {
        using var owner = CreateAccessClient(userAId);
        using var other = CreateAccessClient(userBId);
        var result = await CompleteChartAsync(owner);
        var id = result.GetProperty("conversationId").GetGuid();
        const string history = "/api/analytics-agent/conversations";
        var chat = $"{history}/{id}";
        var archive = $"{chat}/archive";
        using var rename = await owner.PatchAsJsonAsync(chat, new { title = "Отчёт HR-42" });
        rename.EnsureSuccessStatusCode();
        Assert.Empty((await owner.GetFromJsonAsync<ConversationSummaryResponse[]>($"{history}?search=notpresent"))!);
        Assert.Equal(HttpStatusCode.NotFound, (await other.PutAsync(archive, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsync(archive, null)).StatusCode);
        Assert.Empty((await owner.GetFromJsonAsync<ConversationSummaryResponse[]>(history))!);
        Assert.Single((await owner.GetFromJsonAsync<ConversationSummaryResponse[]>($"{history}?archived=true&search=hr-42"))!);
        Assert.Empty((await other.GetFromJsonAsync<ConversationSummaryResponse[]>($"{history}?archived=true"))!);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(chat)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(archive)).StatusCode);
        Assert.Single((await owner.GetFromJsonAsync<ConversationSummaryResponse[]>(history))!);
    }

    [Fact]
    public async Task OwnerCanRenameAndDeleteChat_WithoutRemovingItsReport()
    {
        using var owner = CreateAccessClient(userAId);
        using var other = CreateAccessClient(userBId);
        var result = await CompleteChartAsync(owner);
        var conversationId = result.GetProperty("conversationId").GetGuid();
        var reportId = result.GetProperty("reportId").GetString();
        const string history = "/api/analytics-agent/conversations";
        var chat = $"{history}/{conversationId}";

        using var invalid = await owner.PatchAsJsonAsync(chat, new { title = "   " });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var otherRename = await other.PatchAsJsonAsync(chat, new { title = "Чужой чат" });
        Assert.Equal(HttpStatusCode.NotFound, otherRename.StatusCode);
        using var otherDelete = await other.DeleteAsync(chat);
        Assert.Equal(HttpStatusCode.NotFound, otherDelete.StatusCode);

        using var rename = await owner.PatchAsJsonAsync(chat, new { title = "  Численность команды  " });
        Assert.Equal(HttpStatusCode.NoContent, rename.StatusCode);
        var saved = await owner.GetFromJsonAsync<ConversationResponse>(chat);
        Assert.NotNull(saved);
        Assert.Equal("Численность команды", saved.Title);
        var summaries = await owner.GetFromJsonAsync<ConversationSummaryResponse[]>(history);
        Assert.Equal(saved.Title, Assert.Single(summaries!).Title);

        using var delete = await owner.DeleteAsync(chat);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        var remaining = await owner.GetFromJsonAsync<ConversationSummaryResponse[]>(history);
        Assert.Empty(remaining!);
        using var deletedChat = await owner.GetAsync(chat);
        Assert.Equal(HttpStatusCode.NotFound, deletedChat.StatusCode);
        using var continuation = await owner.PostAsJsonAsync("/api/analytics-agent/chat",
            new { conversationId, question = "Продолжи анализ" });
        Assert.Equal(HttpStatusCode.NotFound, continuation.StatusCode);
        using var report = await owner.GetAsync($"/api/reports/{reportId}");
        Assert.Equal(HttpStatusCode.OK, report.StatusCode);
        var retained = await report.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(retained);
        Assert.Null(retained.ConversationId);
    }
}
