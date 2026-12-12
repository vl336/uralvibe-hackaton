using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Configs;
using HrAssistant.Features.IdentityAccess.DTOs.Responses;
using HrAssistant.Features.Reports.Contracts;
using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Api.Tests;

public sealed class ChatsAndReportsEndToEndTests : IAsyncLifetime
{
    private const string TestSigningKey = "test-signing-key-with-sufficient-length-32-chars-minimum";
    private readonly SqliteConnection sqliteConnection = new("DataSource=:memory:");
    private TestWebApplicationFactory factory = null!;
    private Guid userAId;
    private Guid userBId;

    public async Task InitializeAsync()
    {
        await sqliteConnection.OpenAsync();
        factory = new TestWebApplicationFactory(sqliteConnection);

        // Приложение стартует на SQLite. Для фильтра локального режима указываем подключение после старта.
        factory.Services.GetRequiredService<IConfiguration>()["ConnectionStrings:Application"] = "test";
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        await db.Database.EnsureCreatedAsync();

        userAId = Guid.NewGuid();
        userBId = Guid.NewGuid();

        db.UserAccounts.AddRange(
            new UserAccount
            {
                Id = userAId,
                Email = "user-a@metron.local",
                DisplayName = "User A",
                PasswordHash = "hash",
                Role = UserAccount.UserRole,
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow
            },
            new UserAccount
            {
                Id = userBId,
                Email = "user-b@metron.local",
                DisplayName = "User B",
                PasswordHash = "hash",
                Role = UserAccount.UserRole,
                Status = "active",
                CreatedAt = DateTimeOffset.UtcNow
            });

        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await factory.DisposeAsync();
        await sqliteConnection.DisposeAsync();
    }

    [Fact]
    public async Task EndToEnd_Clarification_MultiSql_CompletedContract_ConcurrentRefresh_And_Acl()
    {
        using var ownerClient = factory.CreateClient();
        ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));

        // 1. Первый вопрос: агент запрашивает уточнение -> отчёт НЕ создаётся
        var firstSse = await PostChatAndReadCompletedAsync(ownerClient, new
        {
            question = "Покажи численность ТМК"
        });

        Assert.True(firstSse.GetProperty("needsClarification").GetBoolean());
        Assert.False(firstSse.TryGetProperty("reportId", out _));
        var conversationId = firstSse.GetProperty("conversationId").GetGuid();
        var firstRunId = firstSse.GetProperty("runId").GetString();

        // 2. Второй вопрос в том же conversationId -> серверная история передаётся агенту,
        //    контракт completed сохраняет resultId и charts[], и добавляет reportId
        var secondSse = await PostChatAndReadCompletedAsync(ownerClient, new
        {
            conversationId,
            question = "За 2025 год по месяцам"
        });

        Assert.False(secondSse.GetProperty("needsClarification").GetBoolean());
        Assert.Equal(conversationId, secondSse.GetProperty("conversationId").GetGuid());
        Assert.False(string.IsNullOrWhiteSpace(secondSse.GetProperty("resultId").GetString()));
        var charts = secondSse.GetProperty("charts");
        Assert.Equal(1, charts.GetArrayLength());
        var reportId = secondSse.GetProperty("reportId").GetString()!;
        var secondRunId = secondSse.GetProperty("runId").GetString();
        Assert.NotEqual(firstRunId, secondRunId);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var runs = await db.AnalyticsRuns.Where(run => run.ConversationId == conversationId).ToListAsync();
            Assert.Contains(runs, run => run.Id == firstRunId && run.Status == "needs_clarification");
            Assert.Contains(runs, run => run.Id == secondRunId && run.Status == "completed");
            Assert.Equal(secondRunId, (await db.Reports.SingleAsync(r => r.Id == reportId)).SourceRunId);
        }
        Assert.Equal("Численность ТМК за 2025 год", secondSse.GetProperty("suggestedReportTitle").GetString());

        // Проверка, что сервер передал историю с первым вопросом и уточнением
        Assert.Single(factory.FakeAgent.LastHistory);
        Assert.Equal("Покажи численность ТМК", factory.FakeAgent.LastHistory[0].Question);
        Assert.Contains("Уточните период", factory.FakeAgent.LastHistory[0].Answer);

        // 3. Открытие отчёта без повторного запуска SQL (выбран SQL второго набора ds_2!)
        var callsBeforeOpen = factory.FakeQueryRunner.CallCount;
        var reportResponse = await ownerClient.GetAsync($"/api/reports/{reportId}");
        Assert.Equal(HttpStatusCode.OK, reportResponse.StatusCode);
        var report = await reportResponse.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(report);
        Assert.Equal("draft", report.Status);
        Assert.Equal("text", report.DefaultTab);
        Assert.Equal("text", report.ViewMode);
        Assert.Equal("Численность ТМК за 2025 год", report.Title);
        Assert.Equal("Численность ТМК по месяцам", report.ChartSpec?.Title);
        Assert.Equal("SELECT rep_dt AS month, SUM(hc) AS headcount FROM v_hc GROUP BY rep_dt", report.ExecutedSql);
        Assert.NotNull(report.CurrentSnapshot);
        Assert.Equal(1, report.CurrentSnapshot.SnapshotNo);
        Assert.Equal($"/reports/{reportId}", report.ShareUrl);
        Assert.Equal(callsBeforeOpen, factory.FakeQueryRunner.CallCount);

        // 4. Сохранение черновика с новым названием без запуска SQL
        var patchResponse = await ownerClient.PatchAsJsonAsync($"/api/reports/{reportId}", new UpdateReportRequest(
            Title: "Численность ТМК — сохранённый отчёт",
            ViewMode: "chart",
            Version: report.Version));
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var savedReport = await patchResponse.Content.ReadFromJsonAsync<ReportResponse>();
        Assert.NotNull(savedReport);
        Assert.Equal("saved", savedReport.Status);
        Assert.Equal("Численность ТМК — сохранённый отчёт", savedReport.Title);
        Assert.Equal("chart", savedReport.ViewMode);
        Assert.Equal(2, savedReport.Version);
        Assert.Equal(callsBeforeOpen, factory.FakeQueryRunner.CallCount);

        // 5. Два одновременных refresh -> оба успешны с последовательными snapshotNo (2 и 3), без гонки
        var refreshTask1 = ownerClient.PostAsync($"/api/reports/{reportId}/refresh", content: null);
        var refreshTask2 = ownerClient.PostAsync($"/api/reports/{reportId}/refresh", content: null);
        var refreshResponses = await Task.WhenAll(refreshTask1, refreshTask2);
        Assert.All(refreshResponses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        var snapshots = await ownerClient.GetFromJsonAsync<List<ReportSnapshotDto>>($"/api/reports/{reportId}/snapshots");
        Assert.NotNull(snapshots);
        Assert.Equal(3, snapshots.Count);
        Assert.Equal([3, 2, 1], snapshots.Select(s => s.SnapshotNo).ToArray());

        factory.FakeQueryRunner.ReturnIncompatibleData = true;
        using var invalidRefresh = await ownerClient.PostAsync($"/api/reports/{reportId}/refresh", content: null);
        Assert.Equal(HttpStatusCode.Conflict, invalidRefresh.StatusCode);
        var afterInvalid = await ownerClient.GetFromJsonAsync<ReportResponse>($"/api/reports/{reportId}");
        Assert.Equal(3, afterInvalid?.CurrentSnapshot?.SnapshotNo);

        // 6. Доступ чужого пользователя (userB) к чату, отчёту и снимкам запрещён (403)
        using var otherClient = factory.CreateClient();
        otherClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userBId));

        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/analytics-agent/conversations/{conversationId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.GetAsync($"/api/reports/{reportId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.GetAsync($"/api/reports/{reportId}/snapshots")).StatusCode);

        // 7. Выдача права просмотра отчёта пользователю userB
        var grantResponse = await ownerClient.PostAsJsonAsync($"/api/reports/{reportId}/access", new GrantReportAccessRequest(userBId.ToString()));
        Assert.Equal(HttpStatusCode.OK, grantResponse.StatusCode);

        // userB может открыть отчёт и снимки, но НЕ может открыть исходный чат
        Assert.Equal(HttpStatusCode.OK, (await otherClient.GetAsync($"/api/reports/{reportId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await otherClient.GetAsync($"/api/reports/{reportId}/snapshots")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otherClient.GetAsync($"/api/analytics-agent/conversations/{conversationId}")).StatusCode);

        // Проверка области данных: если у отчёта ограниченная DataScope (например, только admin), userB с ролью user получает 403
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var r = await db.Reports.SingleAsync(x => x.Id == reportId);
            r.DataScope = """{"sourceId":"hr","classification":"synthetic","allowedRoles":["admin"]}""";
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.GetAsync($"/api/reports/{reportId}")).StatusCode);

        // Вернём допустимый DataScope и отзовём доступ -> userB снова получает 403
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var r = await db.Reports.SingleAsync(x => x.Id == reportId);
            r.DataScope = """{"sourceId":"hr","classification":"synthetic"}""";
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.OK, (await otherClient.GetAsync($"/api/reports/{reportId}")).StatusCode);

        var revokeResponse = await ownerClient.DeleteAsync($"/api/reports/{reportId}/access/{userBId}");
        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await otherClient.GetAsync($"/api/reports/{reportId}")).StatusCode);
    }

    [Fact]
    public async Task LegacyReport_OpensLocally_AndAnalyticsIsBlockedInProduction()
    {
        const string reportId = "rpt_legacy";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            db.Reports.Add(new Report
            {
                Id = reportId,
                Title = "Старый отчёт",
                OwnerId = "local-synthetic",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        using var localClient = factory.CreateClient();
        localClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        var legacy = await localClient.GetFromJsonAsync<ReportResponse>($"/api/reports/{reportId}");
        Assert.Equal(reportId, legacy?.Id);
        Assert.Null(legacy?.CurrentSnapshot);
        Assert.False(legacy?.Capabilities?.CanShare);

        await using var production = new TestWebApplicationFactory(sqliteConnection, "Production");
        using var productionClient = production.CreateClient();
        productionClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        using var reportResponse = await productionClient.GetAsync($"/api/reports/{reportId}");
        Assert.Equal(HttpStatusCode.Forbidden, reportResponse.StatusCode);
        using var chatResponse = await productionClient.PostAsJsonAsync("/api/analytics-agent/chat", new { question = "Тест" });
        Assert.Equal(HttpStatusCode.Forbidden, chatResponse.StatusCode);
    }

    [Fact]
    public async Task AccessAdmin_UsesFourRolesAndReplacesRoleAndOrganizationScope()
    {
        using var memberClient = factory.CreateClient();
        memberClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        using var deniedResponse = await memberClient.GetAsync("/api/admin/roles");
        Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            var admin = await db.UserAccounts.SingleAsync(user => user.Id == userAId);
            admin.Role = UserAccount.AdminRole;
            db.AccessRoles.AddRange(
                new AccessRole { Code = "ADMIN", Name = "Администратор", Permissions = ["access.roles.manage"] },
                new AccessRole
                {
                    Code = "HR",
                    Name = "HR",
                    Permissions = ["analytics.execute"],
                    DataGrants = """[{"sourceKey":"hr","allowedColumns":["department"],"allowedMetrics":["headcount"],"operation":"read"}]"""
                },
                new AccessRole { Code = "MANAGER", Name = "Руководитель", Permissions = ["analytics.execute"] },
                new AccessRole { Code = "MEMBER", Name = "Участник" });
            await db.SaveChangesAsync();
        }

        using var adminClient = factory.CreateClient();
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        using var rolesResponse = await adminClient.GetAsync("/api/admin/roles");
        Assert.Equal(HttpStatusCode.OK, rolesResponse.StatusCode);
        using (var rolesJson = JsonDocument.Parse(await rolesResponse.Content.ReadAsStringAsync()))
        {
            var roleCodes = rolesJson.RootElement.GetProperty("roles")
                .EnumerateArray()
                .Select(role => role.GetProperty("code").GetString())
                .ToArray();
            Assert.Equal(new[] { "ADMIN", "HR", "MANAGER", "MEMBER" }, roleCodes);
        }

        using var unknownRoleResponse = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{userBId}/roles",
            new
            {
                roleCode = "HR_ANALYST",
                allOrganizations = false,
                organizationScopes = new[] { new { organizationUnitId = 101, includeChildren = true } }
            });
        Assert.Equal(HttpStatusCode.BadRequest, unknownRoleResponse.StatusCode);

        using var assignHrResponse = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{userBId}/roles",
            new
            {
                roleCode = "HR",
                allOrganizations = false,
                organizationScopes = new[] { new { organizationUnitId = 101, includeChildren = true } }
            });
        Assert.Equal(HttpStatusCode.NoContent, assignHrResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            Assert.Equal("HR", (await db.UserAccounts.SingleAsync(user => user.Id == userBId)).Role);
            var roleScope = await db.UserRoleScopes.SingleAsync(item => item.UserId == userBId);
            Assert.False(roleScope.AllOrganizations);
            Assert.Contains("\"organizationUnitId\":101", roleScope.OrganizationScopes);
            Assert.Contains("\"includeChildren\":true", roleScope.OrganizationScopes);
        }

        using var participantClient = factory.CreateClient();
        participantClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userBId));
        var assignedAccess = Assert.IsType<CurrentUserAccessResponse>(
            await participantClient.GetFromJsonAsync<CurrentUserAccessResponse>("/api/users/me/access"));
        Assert.False(assignedAccess.AllOrganizations);
        Assert.Equal(new OrganizationScopeResponse(101, true), Assert.Single(assignedAccess.OrganizationScopes));
        Assert.Equal("HR", assignedAccess.Role.Code);
        Assert.Equal("analytics.execute", Assert.Single(assignedAccess.Role.Permissions));
        Assert.Equal("headcount", Assert.Single(Assert.Single(assignedAccess.Role.DataGrants).AllowedMetrics));

        var adminAccess = Assert.IsType<CurrentUserAccessResponse>(
            await adminClient.GetFromJsonAsync<CurrentUserAccessResponse>("/api/users/me/access"));
        Assert.Equal("ADMIN", adminAccess.Role.Code);
        Assert.Empty(adminAccess.OrganizationScopes);

        using var currentUserResponse = await participantClient.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, currentUserResponse.StatusCode);
        using (var currentUserJson = JsonDocument.Parse(await currentUserResponse.Content.ReadAsStringAsync()))
        {
            Assert.Equal("HR", currentUserJson.RootElement.GetProperty("role").GetString());
        }

        using var assignMemberResponse = await adminClient.PutAsJsonAsync(
            $"/api/admin/users/{userBId}/roles",
            new
            {
                roleCode = "MEMBER",
                allOrganizations = false,
                organizationScopes = Array.Empty<object>()
            });
        Assert.Equal(HttpStatusCode.NoContent, assignMemberResponse.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
            Assert.Equal(UserAccount.UserRole, (await db.UserAccounts.SingleAsync(user => user.Id == userBId)).Role);
            Assert.False(await db.UserRoleScopes.AnyAsync(item => item.UserId == userBId));
        }

        using var participantResponse = await participantClient.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, participantResponse.StatusCode);
        using var participantJson = JsonDocument.Parse(await participantResponse.Content.ReadAsStringAsync());
        Assert.Equal("MEMBER", participantJson.RootElement.GetProperty("role").GetString());

        var memberAccess = Assert.IsType<CurrentUserAccessResponse>(
            await participantClient.GetFromJsonAsync<CurrentUserAccessResponse>("/api/users/me/access"));
        Assert.Equal("MEMBER", memberAccess.Role.Code);
        Assert.Empty(memberAccess.OrganizationScopes);
        Assert.Empty(memberAccess.Role.Permissions);
    }

    [Fact]
    public async Task CurrentUser_CanRenameOnlyOwnProfile()
    {
        using var owner = factory.CreateClient();
        using var anonymousUpdate = await owner.PatchAsJsonAsync("/api/users/me", new { name = "Новое имя" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousUpdate.StatusCode);
        using var anonymousAccess = await owner.GetAsync("/api/users/me/access");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousAccess.StatusCode);

        owner.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userAId));
        using var invalid = await owner.PatchAsJsonAsync("/api/users/me", new { name = "  " });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var updated = await owner.PatchAsJsonAsync("/api/users/me", new { name = "  Новое имя  ", userId = userBId });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var profile = Assert.IsType<CurrentUserResponse>(await updated.Content.ReadFromJsonAsync<CurrentUserResponse>());
        Assert.Equal(userAId, profile.Id);
        Assert.Equal("Новое имя", profile.Name);
        Assert.Equal("user-a@metron.local", profile.Email);
        Assert.Equal(profile, await owner.GetFromJsonAsync<CurrentUserResponse>("/api/users/me"));

        using var other = factory.CreateClient();
        other.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", IssueJwt(userBId));
        var otherProfile = await other.GetFromJsonAsync<CurrentUserResponse>("/api/users/me");
        Assert.Equal("User B", otherProfile?.Name);
    }

    private static string IssueJwt(Guid userId)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "metron-test",
            audience: "metron-test",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task<JsonElement> PostChatAndReadCompletedAsync(HttpClient client, object payload)
    {
        using var response = await client.PostAsJsonAsync("/api/analytics-agent/chat", payload);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();

        string? currentEvent = null;
        foreach (var line in body.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.StartsWith("event:", StringComparison.Ordinal))
            {
                currentEvent = trimmed["event:".Length..].Trim();
            }
            else if (trimmed.StartsWith("data:", StringComparison.Ordinal) && currentEvent == "completed")
            {
                var json = trimmed["data:".Length..].Trim();
                using var doc = JsonDocument.Parse(json);
                return doc.RootElement.Clone();
            }
        }

        throw new InvalidOperationException($"В ответе SSE не найдено событие completed. Тело: {body}");
    }

    private sealed class TestWebApplicationFactory(SqliteConnection connection, string environment = "Development")
        : WebApplicationFactory<Program>
    {
        public FakeAiAgent FakeAgent { get; } = new();
        public FakeAnalyticsQueryRunner FakeQueryRunner { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Application"] = string.Empty,
                    ["Identity:Issuer"] = "metron-test",
                    ["Identity:Audience"] = "metron-test",
                    ["Identity:SigningKey"] = TestSigningKey,
                    ["Identity:AllowedOrigins:0"] = "https://localhost:5173"
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<HrAssistantDbContext>>();
                services.RemoveAll<DbContextOptions<HrAssistantDbContext>>();
                services.RemoveAll<HrAssistantDbContext>();
                services.AddDbContext<HrAssistantDbContext>(options => options.UseSqlite(connection));

                services.AddSingleton<IStartupFilter, LoopbackTestRequests>();
                services.RemoveAll<IAiAgent>();
                services.AddSingleton<IAiAgent>(FakeAgent);

                services.RemoveAll<IAnalyticsQueryRunner>();
                services.AddSingleton<IAnalyticsQueryRunner>(FakeQueryRunner);
            });
        }
    }

    private sealed class LoopbackTestRequests : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, proceed) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Loopback;
                await proceed(context);
            });
            next(app);
        };
    }

    private sealed class FakeAiAgent : IAiAgent
    {
        public IReadOnlyList<ConversationTurn> LastHistory { get; private set; } = [];

        public Task<AiAgentResult> AskAsync(string question, IReadOnlyList<ConversationTurn> history, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public async IAsyncEnumerable<AgentStreamEvent> StreamAsync(
            string question,
            IReadOnlyList<ConversationTurn> history,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            LastHistory = history;
            await Task.Yield();

            if (history.Count == 0)
            {
                yield return new AgentStreamCompleted(new AiAgentResult(
                    "Уточните период: за какой год показать численность?",
                    NeedsClarification: true,
                    Model: "fake-model",
                    DataSets: []));
                yield break;
            }

            var ds1 = new QueryDataSet(
                "Результат 1",
                ["cnt"],
                [new Dictionary<string, JsonElement> { ["cnt"] = JsonDocument.Parse("1").RootElement }],
                false,
                "ds_1",
                "hr",
                "SELECT COUNT(*) AS cnt FROM d_org",
                new HashSet<string>(["cnt"]));

            var ds2 = new QueryDataSet(
                "Результат 2",
                ["month", "headcount"],
                [new Dictionary<string, JsonElement>
                {
                    ["month"] = JsonDocument.Parse("\"2025-01-31\"").RootElement,
                    ["headcount"] = JsonDocument.Parse("1240").RootElement
                }],
                false,
                "ds_2",
                "hr",
                "SELECT rep_dt AS month, SUM(hc) AS headcount FROM v_hc GROUP BY rep_dt",
                new HashSet<string>(["headcount"]));

            var answer = """
                Численность ТМК в январе 2025 года составила 1240 чел.

                ```recharts
                {
                  "dataSetId": "ds_2",
                  "suggestedReportTitle": "Численность ТМК за 2025 год",
                  "chartSpec": {
                    "version": 1,
                    "type": "line",
                    "title": "Численность ТМК по месяцам",
                    "categoryKey": "month",
                    "series": [
                      { "dataKey": "headcount", "label": "Численность", "unit": "чел." }
                    ]
                  }
                }
                ```
                """;

            yield return new AgentStreamCompleted(new AiAgentResult(
                answer,
                NeedsClarification: false,
                Model: "fake-model",
                DataSets: [ds1, ds2])
            {
                ExecutedSql = [ds1.Sql, ds2.Sql]
            });
        }
    }

    private sealed class FakeAnalyticsQueryRunner : IAnalyticsQueryRunner
    {
        public int CallCount { get; private set; }
        public bool ReturnIncompatibleData { get; set; }

        public Task<QueryDataSet> ExecuteAsync(string sourceId, string sql, CancellationToken cancellationToken)
        {
            CallCount++;
            if (ReturnIncompatibleData)
            {
                return Task.FromResult(new QueryDataSet("Несовместимый набор", ["month"], [], false,
                    "ds_invalid", sourceId, sql, new HashSet<string>()));
            }

            return Task.FromResult(new QueryDataSet(
                "Обновлённый набор",
                ["month", "headcount"],
                [new Dictionary<string, JsonElement>
                {
                    ["month"] = JsonDocument.Parse("\"2025-02-28\"").RootElement,
                    ["headcount"] = JsonDocument.Parse("1255").RootElement
                }],
                false,
                "ds_refreshed",
                sourceId,
                sql,
                new HashSet<string>(["headcount"])));
        }
    }
}
