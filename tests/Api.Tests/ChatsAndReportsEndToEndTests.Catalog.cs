using System.Net;
using System.Net.Http.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task ReportCatalog_ListsOnlySavedReportsWithoutDataOrSql()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var draft = await CompleteChartAsync(owner);
        var reportId = draft.GetProperty("reportId").GetString();
        Assert.Empty((await ListReportsAsync(owner)).Items);
        using var failedFavorite = await owner.PutAsync($"/api/reports/{reportId}/favorite", null);
        Assert.Equal(HttpStatusCode.NotFound, failedFavorite.StatusCode);

        using var saved = await owner.PatchAsJsonAsync($"/api/reports/{reportId}", new UpdateReportRequest(Title: "Отчёт по ТМК"));
        saved.EnsureSuccessStatusCode();
        var result = await ListReportsAsync(owner, "type=chart&query=отчет&period=7");
        var item = Assert.Single(result.Items);
        Assert.Equal(reportId, item.Id);
        Assert.Equal("User A", item.Author);
        Assert.Equal("owned", item.Scope);
        Assert.Equal("chart", item.Type);
        Assert.Equal(1, item.Rows);
        Assert.True(item.Capabilities.CanRefresh);
        Assert.Equal($"/workspace?reportId={reportId}", item.ShareUrl);
        Assert.Empty((await ListReportsAsync(viewer)).Items);
        Assert.Empty((await ListReportsAsync(viewer, "scope=shared")).Items);
        Assert.Empty((await ListReportsAsync(owner, "type=table")).Items);

        var raw = await owner.GetStringAsync("/api/reports");
        Assert.DoesNotContain("SELECT", raw);
        Assert.DoesNotContain("\"headcount\"", raw);
        Assert.DoesNotContain("sourceText", raw);
        Assert.DoesNotContain("currentSnapshot", raw);
    }

    [Fact]
    public async Task ReportCatalog_ChecksAccessBeforeCountsAuthorsAndPagination()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var blocked = await CreateEmptyReportAsync(owner, "А. Ограниченный");
        var allowed = await CreateEmptyReportAsync(owner, "Б. Доступный");
        await GrantViewerAsync(owner, blocked, userBId);
        await GrantViewerAsync(owner, allowed, userBId);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var report = await db.Reports.SingleAsync(r => r.Id == blocked);
            report.DataScope = """{"sourceId":"hr","classification":"synthetic","allowedRoles":["ADMIN"]}""";
            await db.SaveChangesAsync();
        }

        var result = await ListReportsAsync(viewer, "scope=shared&sort=title&limit=1&author=User%20A");
        Assert.Equal(1, result.Total);
        Assert.Equal(["User A"], result.Authors);
        var item = Assert.Single(result.Items);
        Assert.Equal(allowed, item.Id);
        Assert.False(item.Capabilities.CanEdit);
        Assert.False(item.Capabilities.CanRefresh);
        Assert.Equal("shared", item.Scope);
        Assert.Empty((await ListReportsAsync(viewer, "scope=shared&offset=1")).Items);
        Assert.Empty((await ListReportsAsync(viewer, "scope=shared&author=User%20B")).Items);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PutAsync($"/api/reports/{blocked}/favorite", null)).StatusCode);

        using var revoke = await owner.DeleteAsync($"/api/reports/{allowed}/access/{userBId}");
        revoke.EnsureSuccessStatusCode();
        var denied = await ListReportsAsync(viewer, "scope=shared");
        Assert.Empty(denied.Items);
        Assert.Empty(denied.Authors);
        Assert.Equal(0, denied.Total);
    }

    [Fact]
    public async Task ReportCatalog_FavoritesArePerUserAndIdempotent()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var id = await CreateEmptyReportAsync(owner, "Избранное");
        var url = $"/api/reports/{id}/favorite";
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PutAsync(url, null)).StatusCode);
        await GrantViewerAsync(owner, id, userBId);

        Assert.Equal(HttpStatusCode.NoContent, (await viewer.PutAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await viewer.PutAsync(url, null)).StatusCode);
        var item = Assert.Single((await ListReportsAsync(viewer, "scope=shared&favorites=only")).Items);
        Assert.True(item.IsFavorite);
        Assert.Empty((await ListReportsAsync(owner, "favorites=only")).Items);

        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsync(url, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await viewer.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await viewer.DeleteAsync(url)).StatusCode);
        Assert.Empty((await ListReportsAsync(viewer, "scope=shared&favorites=only")).Items);
        Assert.True(Assert.Single((await ListReportsAsync(owner, "favorites=only")).Items).IsFavorite);
    }

    [Fact]
    public async Task ReportCatalog_FavoritesCombinesOwnedAndSharedBeforeFilteringAndPaging()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var owned = await CreateEmptyReportAsync(viewer, "Б. Найм");
        var shared = await CreateEmptyReportAsync(owner, "А. Численность");
        await CreateEmptyReportAsync(viewer, "Без звезды");
        await GrantViewerAsync(owner, shared, userBId);
        using var markOwned = await viewer.PutAsync($"/api/reports/{owned}/favorite", null);
        using var markShared = await viewer.PutAsync($"/api/reports/{shared}/favorite", null);
        markOwned.EnsureSuccessStatusCode();
        markShared.EnsureSuccessStatusCode();

        const string query = "scope=favorites&sort=title&limit=1";
        var first = await ListReportsAsync(viewer, query);
        Assert.Equal(2, first.Total);
        Assert.Equal(["User A", "User B"], first.Authors);
        var firstItem = Assert.Single(first.Items);
        Assert.Equal(shared, firstItem.Id);
        Assert.Equal("shared", firstItem.Scope);
        Assert.True(firstItem.IsFavorite);
        Assert.False(firstItem.Capabilities.CanEdit);
        var next = Assert.Single((await ListReportsAsync(viewer, query + "&offset=1")).Items);
        Assert.Equal(owned, next.Id);
        Assert.Equal("owned", next.Scope);
        Assert.True(next.IsFavorite);
        Assert.True(next.Capabilities.CanEdit);
        var filtered = await ListReportsAsync(viewer, "scope=favorites&query=найм&author=User%20B");
        Assert.Equal(owned, Assert.Single(filtered.Items).Id);
        Assert.Empty((await ListReportsAsync(owner, "scope=favorites")).Items);

        using var revoke = await owner.DeleteAsync($"/api/reports/{shared}/access/{userBId}");
        revoke.EnsureSuccessStatusCode();
        var remaining = await ListReportsAsync(viewer, query);
        Assert.Equal(1, remaining.Total);
        Assert.Equal(["User B"], remaining.Authors);
        Assert.Equal(owned, Assert.Single(remaining.Items).Id);
    }

    [Fact]
    public async Task ReportCatalog_FullReportReturnsOnlyMyFavoriteWithoutChangingVersion()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var id = await CreateEmptyReportAsync(owner, "Найм");
        await GrantViewerAsync(owner, id, userBId);
        var url = $"/api/reports/{id}";
        var before = await owner.GetFromJsonAsync<ReportResponse>(url);
        Assert.NotNull(before);
        Assert.False(before.IsFavorite);
        using var favorite = await viewer.PutAsync(url + "/favorite", null);
        favorite.EnsureSuccessStatusCode();
        var marked = await viewer.GetFromJsonAsync<ReportResponse>(url);
        Assert.NotNull(marked);
        Assert.True(marked.IsFavorite);
        Assert.Equal(before.Version, marked.Version);
        Assert.Equal(before.UpdatedAt, marked.UpdatedAt);
        Assert.False((await owner.GetFromJsonAsync<ReportResponse>(url))?.IsFavorite);
        using var remove = await viewer.DeleteAsync(url + "/favorite");
        remove.EnsureSuccessStatusCode();
        Assert.False((await viewer.GetFromJsonAsync<ReportResponse>(url))?.IsFavorite);
        Assert.Empty((await ListReportsAsync(viewer, "scope=favorites")).Items);

        using var add = await owner.PutAsync(url + "/favorite", null);
        add.EnsureSuccessStatusCode();
        using var rename = await owner.PatchAsJsonAsync(url, new UpdateReportRequest(Title: "Найм по годам"));
        rename.EnsureSuccessStatusCode();
        Assert.True((await rename.Content.ReadFromJsonAsync<ReportResponse>())?.IsFavorite);
    }

    [Fact]
    public async Task ReportCatalog_ChangedDepartmentHidesOldFavoritesBeforePagination()
    {
        await AssignManagerScopeAsync(userAId, 101);
        using var owner = CreateAccessClient(userAId);
        var oldId = await CreateEmptyReportAsync(owner, "А. Прежнее подразделение");
        var favorite = $"/api/reports/{oldId}/favorite";
        using var marked = await owner.PutAsync(favorite, null);
        marked.EnsureSuccessStatusCode();
        Assert.Equal(oldId, Assert.Single((await ListReportsAsync(owner, "favorites=only")).Items).Id);

        await AssignManagerScopeAsync(userAId, 102);
        var firstId = await CreateEmptyReportAsync(owner, "Б. Февраль");
        var lastId = await CreateEmptyReportAsync(owner, "В. Март");
        var first = await ListReportsAsync(owner, "sort=title&limit=1");
        Assert.Equal(2, first.Total);
        var report = Assert.Single(first.Items);
        Assert.Equal(firstId, report.Id);
        Assert.False(report.Capabilities.CanShare);
        Assert.False(report.Capabilities.CanViewSql);
        var next = await ListReportsAsync(owner, "sort=title&offset=1&limit=1");
        Assert.Equal(lastId, Assert.Single(next.Items).Id);
        Assert.Empty((await ListReportsAsync(owner, "favorites=only")).Items);
        Assert.Empty((await ListReportsAsync(owner, "scope=favorites")).Items);

        using var add = await owner.PutAsync(favorite, null);
        using var remove = await owner.DeleteAsync(favorite);
        Assert.Equal(HttpStatusCode.Forbidden, add.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, remove.StatusCode);
        await AssignManagerScopeAsync(userAId, 101);
        Assert.Equal(oldId, Assert.Single((await ListReportsAsync(owner, "favorites=only")).Items).Id);
    }

    [Fact]
    public async Task ReportCatalog_ChangedViewerScopeHidesSharedAuthorsAndTotals()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var id = await CreateEmptyReportAsync(owner, "Общий отчёт");
        await GrantViewerAsync(owner, id, userBId);
        var favorite = $"/api/reports/{id}/favorite";
        using var marked = await viewer.PutAsync(favorite, null);
        marked.EnsureSuccessStatusCode();
        Assert.Equal(id, Assert.Single((await ListReportsAsync(viewer, "scope=shared&favorites=only")).Items).Id);

        await AssignManagerScopeAsync(userBId, 101);
        var hidden = await ListReportsAsync(viewer, "scope=shared");
        Assert.Empty(hidden.Items);
        Assert.Empty(hidden.Authors);
        Assert.Equal(0, hidden.Total);
        using var remove = await viewer.DeleteAsync(favorite);
        Assert.Equal(HttpStatusCode.Forbidden, remove.StatusCode);
    }

    [Fact]
    public async Task ReportCatalog_FiltersSortsAndPages()
    {
        using var owner = CreateAccessClient(userAId);
        var oldId = await CreateEmptyReportAsync(owner, "Январь");
        var newId = await CreateEmptyReportAsync(owner, "Апрель");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var older = await db.Reports.SingleAsync(r => r.Id == oldId);
            older.UpdatedAt = DateTimeOffset.UtcNow.AddDays(-7);
            await db.SaveChangesAsync();
        }
        var result = await ListReportsAsync(owner, "period=30&offset=1&limit=1&sort=title");
        Assert.Equal(1, result.Limit);
        Assert.Equal(1, result.Offset);
        Assert.Equal(2, result.Total);
        Assert.Equal(oldId, Assert.Single(result.Items).Id);
        Assert.Equal(newId, Assert.Single((await ListReportsAsync(owner, "period=7")).Items).Id);
        Assert.Equal(oldId, (await ListReportsAsync(owner, "sort=oldest")).Items.First().Id);
        Assert.Equal(newId, (await ListReportsAsync(owner)).Items.First().Id);
        using var favorite = await owner.PutAsync($"/api/reports/{oldId}/favorite", null);
        favorite.EnsureSuccessStatusCode();
        Assert.Equal(oldId, (await ListReportsAsync(owner, "sort=favorites")).Items.First().Id);
    }

    [Theory]
    [InlineData("limit=0")]
    [InlineData("limit=101")]
    [InlineData("offset=-1")]
    [InlineData("scope=everyone")]
    [InlineData("sort=unknown")]
    [InlineData("period=2")]
    [InlineData("favorites=yes")]
    [InlineData("type=unknown")]
    public async Task ReportCatalog_RejectsInvalidFilters(string query)
    {
        using var client = CreateAccessClient(userAId);
        using var response = await client.GetAsync($"/api/reports?{query}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<string> CreateEmptyReportAsync(HttpClient owner, string title)
    {
        using var result = await owner.PostAsJsonAsync("/api/reports", new { title });
        result.EnsureSuccessStatusCode();
        var report = await result.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);
        return report.Id;
    }

    private static async Task GrantViewerAsync(HttpClient owner, string reportId, Guid viewer)
    {
        using var result = await owner.PostAsJsonAsync($"/api/reports/{reportId}/access",
            new GrantReportAccessRequest(viewer.ToString()));
        result.EnsureSuccessStatusCode();
    }

    private static async Task<ReportListResponse> ListReportsAsync(HttpClient client, string query = "")
    {
        var result = await client.GetFromJsonAsync<ReportListResponse>($"/api/reports?{query}");
        Assert.NotNull(result);
        return result;
    }
}
