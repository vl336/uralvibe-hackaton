using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Dashboards.DTOs.Requests;
using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Api.Tests;

public sealed partial class ChatsAndReportsEndToEndTests
{
    [Fact]
    public async Task DashboardList_FiltersByConversationWithinOwnerAndAccessScope()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var first = await CreateDashboardAsync(owner, await BuildDashboardRequestAsync(owner));
        var second = await CreateDashboardAsync(owner, await BuildDashboardRequestAsync(owner));
        Assert.NotEqual(first.ConversationId, second.ConversationId);

        var all = await owner.GetFromJsonAsync<DashboardSummary[]>("/api/dashboards");
        Assert.NotNull(all);
        Assert.Equal(new[] { first.Id, second.Id }.Order(), all.Select(item => item.Id).Order());
        foreach (var board in new[] { first, second })
        {
            var path = $"/api/dashboards?conversationId={board.ConversationId}";
            var summary = Assert.Single(await owner.GetFromJsonAsync<DashboardSummary[]>(path) ?? []);
            Assert.Equal(board.Id, summary.Id);
            Assert.Equal(board.ConversationId, summary.ConversationId);
            Assert.Empty(await viewer.GetFromJsonAsync<DashboardSummary[]>(path) ?? []);
        }

        await AssignManagerScopeAsync(userAId, 123);
        Assert.Empty(await owner.GetFromJsonAsync<DashboardSummary[]>($"/api/dashboards?conversationId={first.ConversationId}") ?? []);
    }

    [Fact]
    public async Task Dashboard_RejectsMixingSourcesFromDifferentConversationsOfSameOwner()
    {
        using var owner = CreateAccessClient(userAId);
        var first = await BuildDashboardRequestAsync(owner);
        var second = await BuildDashboardRequestAsync(owner);
        var mixed = first with { Widgets = [first.Widgets[0], second.Widgets[1]] };
        using var create = await owner.PostAsJsonAsync("/api/dashboards", mixed);
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);

        var saved = await CreateDashboardAsync(owner, first);
        using var update = await owner.PutAsJsonAsync($"/api/dashboards/{saved.Id}", mixed with { Version = saved.Version });
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task Dashboard_PersistsLayoutAndSelectedSources_AndRejectsStaleEdits()
    {
        using var owner = CreateAccessClient(userAId);
        var request = await BuildDashboardRequestAsync(owner);
        var first = request.Widgets[0];
        var second = request.Widgets[1];
        var copy = first with { Id = Guid.NewGuid(), Y = 4, W = 12, H = 8, Title = "Копия" };
        var saved = await CreateDashboardAsync(owner, request with { Widgets = [first, second, copy] });
        var path = $"/api/dashboards/{saved.Id}";
        Assert.True(saved.CanEdit);
        Assert.True(saved.CanShare);
        Assert.Equal(1, saved.Version);
        Assert.Equal(2, saved.Sources.Count);
        Assert.Equal(3, Assert.Single(await owner.GetFromJsonAsync<DashboardSummary[]>("/api/dashboards") ?? []).WidgetCount);

        var edit = request with
        {
            Title = "  Сравнение показателей  ",
            Widgets = [second with { X = 0, Y = 6, W = 12, H = 2 }, request.Widgets[3] with { X = 2, Y = 0, W = 10 }],
            Version = saved.Version
        };
        using var update = await owner.PutAsJsonAsync(path, edit);
        update.EnsureSuccessStatusCode();
        using var stale = await owner.PutAsJsonAsync(path, edit);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var reopened = await owner.GetFromJsonAsync<DashboardResponse>(path);
        Assert.NotNull(reopened);
        Assert.Equal(2, reopened.Version);
        Assert.Equal("Сравнение показателей", reopened.Title);
        Assert.Equal(edit.Widgets, reopened.Widgets);
        Assert.Equal(edit.Widgets.Select(item => item.SourceId), reopened.Sources.Select(item => item.Id));
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);

        using var deleted = await owner.DeleteAsync(path);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var missing = await owner.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Empty(await owner.GetFromJsonAsync<DashboardSummary[]>("/api/dashboards") ?? []);
    }

    [Fact]
    public async Task Dashboard_KeepsChartViewPerWidget()
    {
        using var owner = CreateAccessClient(userAId);
        var request = await BuildDashboardRequestAsync(owner);
        var first = request.Widgets.First(widget => widget.SourceId.Contains(":chart:")) with { X = 0, Y = 0, ChartView = "area" };
        var copy = first with { Id = Guid.NewGuid(), X = 6, ChartView = "horizontal-bar" };
        var saved = await CreateDashboardAsync(owner, request with { Widgets = [first, copy] });
        Assert.Equal(first, saved.Widgets[0]);
        Assert.Equal(copy, saved.Widgets[1]);
        var original = Assert.Single(saved.Sources).ChartSpec;
        var path = $"/api/dashboards/{saved.Id}";
        var edit = request with { Widgets = [first with { ChartView = "line" }, copy], Version = saved.Version };
        using var update = await owner.PutAsJsonAsync(path, edit);
        update.EnsureSuccessStatusCode();
        using var refresh = await owner.PostAsync($"{path}/refresh", null);
        refresh.EnsureSuccessStatusCode();
        var reopened = await owner.GetFromJsonAsync<DashboardResponse>(path);
        Assert.NotNull(reopened);
        Assert.Equal(edit.Widgets, reopened.Widgets);
        Assert.NotNull(original);
        Assert.Equal(original.Type, Assert.Single(reopened.Sources).ChartSpec?.Type);

        using var reset = await owner.PutAsJsonAsync(path, edit with
        {
            Version = reopened.Version,
            Widgets = [first with { ChartView = null }, copy]
        });
        reset.EnsureSuccessStatusCode();
        var json = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.False(json.GetProperty("widgets")[0].TryGetProperty("chartView", out _));
        Assert.Equal("horizontal-bar", json.GetProperty("widgets")[1].GetProperty("chartView").GetString());
    }

    [Fact]
    public async Task Dashboard_RejectsInvalidChartViews()
    {
        using var owner = CreateAccessClient(userAId);
        var request = await BuildDashboardRequestAsync(owner);
        var chart = request.Widgets.First(widget => widget.SourceId.Contains(":chart:"));
        var table = request.Widgets.First(widget => widget.SourceId.Contains(":table:"));
        var kpi = request.Widgets.First(widget => widget.SourceId.Contains(":kpi:"));
        DashboardWidget[] invalid = [
            chart with { ChartView = "unknown" },
            table with { ChartView = "bar" },
            kpi with { ChartView = "line" }
        ];
        foreach (var widget in invalid)
        {
            using var response = await owner.PostAsJsonAsync("/api/dashboards", request with { Widgets = [widget] });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task Dashboard_RejectsInvalidLayoutOrForeignSources()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        var request = await BuildDashboardRequestAsync(owner);
        var first = request.Widgets[0];
        var second = request.Widgets[1];
        SaveDashboardRequest[] invalid =
        [
            request with { Title = "  " },
            request with { Widgets = [] },
            request with { Widgets = [first, second with { X = 5, Y = 3 }] },
            request with { Widgets = [first, second with { Id = first.Id }] },
            request with { Widgets = [first with { X = 7 }] },
            request with { Widgets = [first with { W = 1 }] },
            request with { Widgets = [first with { Y = -1 }] },
            request with { Widgets = [first with { H = 25 }] },
            request with { Widgets = [first with { SourceId = "неизвестный источник" }] }
        ];
        foreach (var draft in invalid)
        {
            using var rejected = await owner.PostAsJsonAsync("/api/dashboards", draft);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        }

        using var foreign = await viewer.PostAsJsonAsync("/api/dashboards", request);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Empty(await owner.GetFromJsonAsync<DashboardSummary[]>("/api/dashboards") ?? []);
        var saved = await CreateDashboardAsync(owner, request);
        using var unversioned = await owner.PutAsJsonAsync($"/api/dashboards/{saved.Id}", request);
        Assert.Equal(HttpStatusCode.BadRequest, unversioned.StatusCode);
        using var switched = await owner.PutAsJsonAsync($"/api/dashboards/{saved.Id}",
            request with { ConversationId = Guid.NewGuid(), Version = saved.Version });
        Assert.Equal(HttpStatusCode.BadRequest, switched.StatusCode);
    }

    [Fact]
    public async Task Dashboard_RefreshReadsLatestHeadcountFromSQLiteForChartAndKpi()
    {
        using var owner = CreateAccessClient(userAId);
        factory.FakeAgent.RefreshPlan = JsonSerializer.Serialize(new AnalyticsPlan("headcount", ["month"], [], null, null, null));
        var completed = await CompleteChartAsync(owner);
        var conversationId = completed.GetProperty("conversationId").GetGuid();
        var library = await owner.GetFromJsonAsync<DashboardSource[]>($"/api/dashboards/library/{conversationId}");
        Assert.NotNull(library);
        var chart = Assert.Single(library, source => source.Kind == "chart");
        var kpi = Assert.Single(library, source => source.Kind == "kpi" && source.Value == "1240");
        Assert.True(chart.CanRefresh);
        var saved = await CreateDashboardAsync(owner, new SaveDashboardRequest("Численность", conversationId,
        [
            new DashboardWidget(Guid.NewGuid(), chart.Id, chart.Title, 0, 0, 8, 4),
            new DashboardWidget(Guid.NewGuid(), kpi.Id, kpi.Title, 8, 0, 4, 2)
        ]));

        // Подставляем штатный исполнитель на стороне refresh. Источник тестового ответа называется hr.
        await using var live = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.PostConfigure<DatabaseConfig>(config => config.SourceId = "hr");
            services.AddScoped<IAnalyticsQueryRunner, AnalyticsQueryRunner>();
        }));
        live.Services.GetRequiredService<IConfiguration>()["ConnectionStrings:Application"] = sqliteConnection.ConnectionString;
        using var client = live.CreateClient();
        client.DefaultRequestHeaders.Authorization = owner.DefaultRequestHeaders.Authorization;
        var calls = factory.FakeAgent.CallCount;
        var path = $"/api/dashboards/{saved.Id}";
        using var update = await client.PostAsync($"{path}/refresh", null);
        update.EnsureSuccessStatusCode();
        var reopened = await owner.GetFromJsonAsync<DashboardResponse>(path);
        Assert.NotNull(reopened);
        var rows = Assert.Single(reopened.Sources, source => source.Id == chart.Id).Rows;
        Assert.NotNull(rows);
        Assert.Equal(6354, Assert.Single(rows)["headcount"].GetInt32());
        Assert.Equal("6354", Assert.Single(reopened.Sources, source => source.Id == kpi.Id).Value);
        Assert.Equal(calls, factory.FakeAgent.CallCount);
        Assert.Equal(0, factory.FakeQueryRunner.CallCount);
    }

    [Fact]
    public async Task Dashboard_RefreshesEachDataSetOnce_AndKeepsLastSnapshotWhenRefreshFails()
    {
        using var owner = CreateAccessClient(userAId);
        var request = await BuildDashboardRequestAsync(owner);
        var duplicate = request.Widgets[0] with { Id = Guid.NewGuid(), Y = 16 };
        request = request with { Widgets = [.. request.Widgets, duplicate] };
        var saved = await CreateDashboardAsync(owner, request);
        var path = $"/api/dashboards/{saved.Id}";
        var agentCalls = factory.FakeAgent.CallCount;
        using var update = await owner.PostAsync($"{path}/refresh", null);
        update.EnsureSuccessStatusCode();
        var refreshed = await update.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(refreshed);
        Assert.Equal(2, factory.FakeQueryRunner.CallCount);
        Assert.Equal(saved.Widgets, refreshed.Widgets);
        Assert.Equal(saved.Version + 1, refreshed.Version);
        Assert.Contains(refreshed.Sources, source => source.Kind == "kpi" && source.Value == "1255");
        Assert.Contains(refreshed.Sources, source => source.Kind == "kpi" && source.Value == "48");
        Assert.DoesNotContain(refreshed.Sources, source => source.Kind == "text");
        Assert.Equal(3, refreshed.Sources.Count(source => source.Kind == "chart"));
        Assert.Equal(2, refreshed.Sources.Count(source => source.Kind == "table"));
        Assert.All(refreshed.Sources.Where(source => source.Kind is "chart" or "table"), source =>
        {
            Assert.True(source.CanRefresh);
            Assert.NotNull(source.Rows);
            var row = Assert.Single(source.Rows);
            if (source.Columns?.Contains("headcount") == true)
            {
                Assert.Equal(1255, row["headcount"].GetInt32());
                Assert.Equal("2025-02-28", row["month"].GetString());
            }
            else
            {
                Assert.Equal(48, row["cnt"].GetInt32());
            }
        });

        using var rename = await owner.PutAsJsonAsync(path,
            request with { Version = refreshed.Version, Title = "Сохранённое обновление" });
        rename.EnsureSuccessStatusCode();
        factory.FakeQueryRunner.ReturnIncompatibleDepartments = true;
        using var invalid = await owner.PostAsync($"{path}/refresh", null);
        Assert.Equal(HttpStatusCode.Conflict, invalid.StatusCode);
        Assert.Equal(4, factory.FakeQueryRunner.CallCount);
        var reopened = await owner.GetFromJsonAsync<DashboardResponse>(path);
        Assert.NotNull(reopened);
        Assert.Equal(refreshed.Version + 1, reopened.Version);
        Assert.Contains(reopened.Sources, source => source.Kind == "kpi" && source.Value == "1255");
        Assert.Contains(reopened.Sources, source => source.Kind == "kpi" && source.Value == "48");
        var original = await owner.GetFromJsonAsync<DashboardSource[]>($"/api/dashboards/library/{saved.ConversationId}");
        Assert.NotNull(original);
        Assert.Contains(original, source => source.Kind == "kpi" && source.Value == "1240");
        Assert.Equal(agentCalls, factory.FakeAgent.CallCount);
    }

    [Fact]
    public async Task Dashboard_RemainsReadableAndRefreshableAfterDeletingTheConversation()
    {
        using var owner = CreateAccessClient(userAId);
        var request = await BuildDashboardRequestAsync(owner);
        var saved = await CreateDashboardAsync(owner, request);
        using var delete = await owner.DeleteAsync($"/api/analytics-agent/conversations/{saved.ConversationId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        using var library = await owner.GetAsync($"/api/dashboards/library/{saved.ConversationId}");
        Assert.Equal(HttpStatusCode.NotFound, library.StatusCode);
        using var duplicate = await owner.PostAsJsonAsync("/api/dashboards", request);
        Assert.Equal(HttpStatusCode.NotFound, duplicate.StatusCode);

        var path = $"/api/dashboards/{saved.Id}";
        var reopened = await owner.GetFromJsonAsync<DashboardResponse>(path);
        Assert.NotNull(reopened);
        Assert.Equal(request.Widgets, reopened.Widgets);
        Assert.Contains(reopened.Sources, source => source.Kind == "kpi" && source.Value == "1240");
        using var refresh = await owner.PostAsync($"{path}/refresh", null);
        refresh.EnsureSuccessStatusCode();
        var refreshed = await refresh.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(refreshed);
        Assert.Contains(refreshed.Sources, source => source.Kind == "kpi" && source.Value == "1255");
    }

    [Fact]
    public async Task Dashboard_LinkGivesOnlyReadAccessToSelectedDataInSameScope_UntilRevoked()
    {
        using var owner = CreateAccessClient(userAId);
        using var viewer = CreateAccessClient(userBId);
        using var anonymous = factory.CreateClient();
        var request = await BuildDashboardRequestAsync(owner);
        var saved = await CreateDashboardAsync(owner, request with { Widgets = [request.Widgets[0]] });
        var path = $"/api/dashboards/{saved.Id}";
        using var share = await owner.PostAsync($"{path}/share", null);
        share.EnsureSuccessStatusCode();
        var link = await share.Content.ReadFromJsonAsync<DashboardShareResponse>();
        Assert.NotNull(link);
        var sharedPath = $"{path}?shareToken={link.Token}";
        Assert.Equal(link.Token, (await owner.GetFromJsonAsync<DashboardResponse>(path))?.ShareToken);
        using var signedOut = await anonymous.GetAsync(sharedPath);
        Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
        using var noToken = await viewer.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, noToken.StatusCode);
        var shared = await viewer.GetFromJsonAsync<DashboardResponse>(sharedPath);
        Assert.NotNull(shared);
        Assert.False(shared.CanEdit);
        Assert.False(shared.CanShare);
        Assert.Null(shared.ShareToken);
        Assert.Empty(Assert.Single(shared.Sources).Question);
        Assert.Empty(await viewer.GetFromJsonAsync<DashboardSummary[]>("/api/dashboards") ?? []);
        using var library = await viewer.GetAsync($"/api/dashboards/library/{saved.ConversationId}?shareToken={link.Token}");
        Assert.Equal(HttpStatusCode.NotFound, library.StatusCode);
        using var edit = await viewer.PutAsJsonAsync(sharedPath, request with { Version = saved.Version });
        Assert.Equal(HttpStatusCode.Forbidden, edit.StatusCode);
        using var refresh = await viewer.PostAsync($"{path}/refresh?shareToken={link.Token}", null);
        Assert.Equal(HttpStatusCode.Forbidden, refresh.StatusCode);
        using var delete = await viewer.DeleteAsync(sharedPath);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        using var revoke = await owner.DeleteAsync($"{path}/share");
        Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);
        using var revoked = await viewer.GetAsync(sharedPath);
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);

        using var reshare = await owner.PostAsync($"{path}/share", null);
        var newLink = await reshare.Content.ReadFromJsonAsync<DashboardShareResponse>();
        Assert.NotNull(newLink);
        Assert.NotEqual(link.Token, newLink.Token);
        await AssignManagerScopeAsync(userBId, 101);
        using var otherScope = await viewer.GetAsync($"{path}?shareToken={newLink.Token}");
        Assert.Equal(HttpStatusCode.Forbidden, otherScope.StatusCode);
    }

    private async Task<SaveDashboardRequest> BuildDashboardRequestAsync(HttpClient owner)
    {
        var completed = await CompleteChartGridAsync(owner);
        var conversationId = completed.GetProperty("conversationId").GetGuid();
        var library = await owner.GetFromJsonAsync<DashboardSource[]>($"/api/dashboards/library/{conversationId}");
        Assert.NotNull(library);
        var widgets = library.Select((source, i) =>
            new DashboardWidget(Guid.NewGuid(), source.Id, source.Title, i % 2 * 6, i / 2 * 4, 6, 4)).ToArray();
        return new SaveDashboardRequest("Численность", conversationId, widgets);
    }

    private static async Task<DashboardResponse> CreateDashboardAsync(HttpClient owner, SaveDashboardRequest request)
    {
        using var response = await owner.PostAsJsonAsync("/api/dashboards", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = await response.Content.ReadFromJsonAsync<DashboardResponse>();
        Assert.NotNull(saved);
        Assert.Equal($"/api/dashboards/{saved.Id}", response.Headers.Location?.AbsolutePath);
        return saved;
    }
}
