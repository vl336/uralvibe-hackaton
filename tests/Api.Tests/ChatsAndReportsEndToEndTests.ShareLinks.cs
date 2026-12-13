using System.Net;
using System.Net.Http.Json;
using HrAssistant.Features.Reports.DTOs.Responses;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task DeleteSavedReport_OnlyOwnerCanDelete_AlsoRevokesLink()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var result = await CompleteChartAsync(owner);
        using var created = await owner.PostAsJsonAsync("/api/reports", new { resultId = result.GetProperty("resultId").GetString() });
        var report = await created.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);
        var path = $"/api/reports/{report.Id}";
        using var shared = await owner.PostAsync($"{path}/share-link", null);
        var link = await shared.Content.ReadFromJsonAsync<ReportShareLinkDto>();
        Assert.NotNull(link);
        var url = $"{path}?shareToken={link.Token}";
        Assert.Equal(HttpStatusCode.OK, (await viewer.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await viewer.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.DeleteAsync(path)).StatusCode);
    }

    [Fact]
    public async Task ShareLink_AllowsAuthorizedUserInSameScope_AndRevokesCleanly()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        using var anonymous = factory.CreateClient();

        var result = await CompleteChartAsync(owner);
        var resultId = result.GetProperty("resultId").GetString();
        using var savedResponse = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        Assert.Equal(HttpStatusCode.Created, savedResponse.StatusCode);
        var savedReport = await savedResponse.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(savedReport);

        var reportPath = $"/api/reports/{savedReport.Id}";
        using var initialGetLink = await owner.GetAsync($"{reportPath}/share-link");
        Assert.Equal(HttpStatusCode.NotFound, initialGetLink.StatusCode);

        using var createdLinkResponse = await owner.PostAsync($"{reportPath}/share-link", null);
        Assert.Equal(HttpStatusCode.OK, createdLinkResponse.StatusCode);
        var createdLink = await createdLinkResponse.Content.ReadFromJsonAsync<ReportShareLinkDto>();
        Assert.NotNull(createdLink);
        Assert.False(string.IsNullOrWhiteSpace(createdLink.Token));
        Assert.Contains($"share={Uri.EscapeDataString(createdLink.Token)}", createdLink.ShareUrl, StringComparison.Ordinal);

        var fetchedLink = await owner.GetFromJsonAsync<ReportShareLinkDto>($"{reportPath}/share-link");
        Assert.NotNull(fetchedLink);
        Assert.Equal(createdLink.Token, fetchedLink.Token);

        using var anonymousRead = await anonymous.GetAsync($"{reportPath}?shareToken={Uri.EscapeDataString(createdLink.Token)}");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousRead.StatusCode);

        using var viewerWithoutToken = await viewer.GetAsync(reportPath);
        Assert.Equal(HttpStatusCode.Forbidden, viewerWithoutToken.StatusCode);

        using var viewerWithToken = await viewer.GetAsync($"{reportPath}?shareToken={Uri.EscapeDataString(createdLink.Token)}");
        Assert.Equal(HttpStatusCode.OK, viewerWithToken.StatusCode);
        var sharedReport = await viewerWithToken.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(sharedReport);
        Assert.Null(sharedReport.ConversationId);
        Assert.False(sharedReport.Capabilities?.CanEdit);
        Assert.False(sharedReport.Capabilities?.CanRefresh);
        Assert.False(sharedReport.Capabilities?.CanShare);

        var sharedCatalog = await viewer.GetFromJsonAsync<ReportListResponse>("/api/reports?scope=shared");
        Assert.NotNull(sharedCatalog);
        Assert.Contains(sharedCatalog.Items, item => item.Id == savedReport.Id && item.Scope == "shared");

        using var revoked = await owner.DeleteAsync($"{reportPath}/share-link");
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);

        using var afterRevokeWithToken = await viewer.GetAsync($"{reportPath}?shareToken={Uri.EscapeDataString(createdLink.Token)}");
        Assert.Equal(HttpStatusCode.Forbidden, afterRevokeWithToken.StatusCode);
        var revokedError = await afterRevokeWithToken.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>();
        Assert.Contains("отозвана", revokedError?.Detail);

        using var afterRevokeWithoutToken = await viewer.GetAsync(reportPath);
        Assert.Equal(HttpStatusCode.Forbidden, afterRevokeWithoutToken.StatusCode);

        var catalogAfterRevoke = await viewer.GetFromJsonAsync<ReportListResponse>("/api/reports?scope=shared");
        Assert.NotNull(catalogAfterRevoke);
        Assert.DoesNotContain(catalogAfterRevoke.Items, item => item.Id == savedReport.Id);
    }

    [Fact]
    public async Task ShareLink_BlocksDifferentScope_AndUsersWithoutSharePermission()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);

        var result = await CompleteChartAsync(owner);
        var resultId = result.GetProperty("resultId").GetString();
        using var savedResponse = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        Assert.Equal(HttpStatusCode.Created, savedResponse.StatusCode);
        var savedReport = await savedResponse.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(savedReport);

        var reportPath = $"/api/reports/{savedReport.Id}";
        using var createdLinkResponse = await owner.PostAsync($"{reportPath}/share-link", null);
        Assert.Equal(HttpStatusCode.OK, createdLinkResponse.StatusCode);
        var createdLink = await createdLinkResponse.Content.ReadFromJsonAsync<ReportShareLinkDto>();
        Assert.NotNull(createdLink);

        await AssignManagerScopeAsync(userBId, 101);

        using var differentScopeRead = await viewer.GetAsync($"{reportPath}?shareToken={Uri.EscapeDataString(createdLink.Token)}");
        Assert.Equal(HttpStatusCode.Forbidden, differentScopeRead.StatusCode);

        using var managerCreateLink = await viewer.PostAsync($"{reportPath}/share-link", null);
        Assert.Equal(HttpStatusCode.Forbidden, managerCreateLink.StatusCode);
    }

    [Fact]
    public async Task ShareLink_RejectsDraft_IsIdempotent_AllowsSnapshots_AndPreservesManualGrants()
    {
        using var owner = CreateAccessClient(userAId);
        using var manualViewer = CreateAccessClient(userBId);

        var draftResult = await CompleteChartAsync(owner);
        var draftReportId = draftResult.GetProperty("reportId").GetString();
        using var draftCreateLink = await owner.PostAsync($"/api/reports/{draftReportId}/share-link", null);
        Assert.Equal(HttpStatusCode.BadRequest, draftCreateLink.StatusCode);

        var resultId = draftResult.GetProperty("resultId").GetString();
        using var savedResponse = await owner.PostAsJsonAsync("/api/reports", new { resultId });
        Assert.Equal(HttpStatusCode.Created, savedResponse.StatusCode);
        var savedReport = await savedResponse.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(savedReport);

        var reportPath = $"/api/reports/{savedReport.Id}";
        using var manualGrant = await owner.PostAsJsonAsync(
            $"{reportPath}/access",
            new HrAssistant.Features.Reports.DTOs.Requests.GrantReportAccessRequest(userBId.ToString()));
        Assert.Equal(HttpStatusCode.OK, manualGrant.StatusCode);

        var firstLink = await (await owner.PostAsync($"{reportPath}/share-link", null))
            .Content.ReadFromJsonAsync<ReportShareLinkDto>();
        var secondLink = await (await owner.PostAsync($"{reportPath}/share-link", null))
            .Content.ReadFromJsonAsync<ReportShareLinkDto>();
        Assert.NotNull(firstLink);
        Assert.NotNull(secondLink);
        Assert.Equal(firstLink.Token, secondLink.Token);

        using var snapshotsRead = await manualViewer.GetAsync(
            $"{reportPath}/snapshots?shareToken={Uri.EscapeDataString(firstLink.Token)}");
        Assert.Equal(HttpStatusCode.OK, snapshotsRead.StatusCode);

        using var revoked = await owner.DeleteAsync($"{reportPath}/share-link");
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);

        using var manualReadAfterRevoke = await manualViewer.GetAsync(reportPath);
        Assert.Equal(HttpStatusCode.OK, manualReadAfterRevoke.StatusCode);

        var reissuedLink = await (await owner.PostAsync($"{reportPath}/share-link", null))
            .Content.ReadFromJsonAsync<ReportShareLinkDto>();
        Assert.NotNull(reissuedLink);
        Assert.NotEqual(firstLink.Token, reissuedLink.Token);
    }
}
