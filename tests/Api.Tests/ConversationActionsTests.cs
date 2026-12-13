using System.Net;
using System.Net.Http.Json;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Reports.DTOs.Responses;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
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
