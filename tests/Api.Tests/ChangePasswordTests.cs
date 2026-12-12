using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Api.Tests;

public sealed class ChangePasswordTests
{
    private const string TestSigningKey = "test-signing-key-with-at-least-32-bytes-length";
    private const string TrustedOrigin = "https://localhost:5173";

    [Fact]
    public async Task ChangePassword_Returns401_WhenUnauthenticated()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        var response = await PostWithOriginAsync(
            client,
            "/api/auth/change-password",
            new { currentPassword = "OldPassword123!", newPassword = "NewPassword123!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_Returns403_WhenOriginNotAllowed()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        await SeedUserAsync(factory.Services, "anna@example.com", "OldPassword123!");
        using var client = factory.CreateClient();

        var accessToken = await LoginAndGetAccessTokenAsync(client, "anna@example.com", "OldPassword123!");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/change-password")
        {
            Content = JsonContent.Create(new { currentPassword = "OldPassword123!", newPassword = "NewPassword123!" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("Origin", "https://evil.example");

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_Returns400_WhenCurrentPasswordIsInvalid()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        await SeedUserAsync(factory.Services, "anna@example.com", "OldPassword123!");
        using var client = factory.CreateClient();

        var accessToken = await LoginAndGetAccessTokenAsync(client, "anna@example.com", "OldPassword123!");
        var response = await PostWithOriginAsync(
            client,
            "/api/auth/change-password",
            new { currentPassword = "WrongPassword123!", newPassword = "NewPassword123!" },
            accessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_CURRENT_PASSWORD", payload.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ChangePassword_Returns400_WhenNewPasswordEqualsCurrentPassword()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        await SeedUserAsync(factory.Services, "anna@example.com", "OldPassword123!");
        using var client = factory.CreateClient();

        var accessToken = await LoginAndGetAccessTokenAsync(client, "anna@example.com", "OldPassword123!");
        var response = await PostWithOriginAsync(
            client,
            "/api/auth/change-password",
            new { currentPassword = "OldPassword123!", newPassword = "OldPassword123!" },
            accessToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_UpdatesPassword_KeepsCurrentSession_AndRevokesOtherSessions()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        await SeedUserAsync(factory.Services, "anna@example.com", "OldPassword123!");

        using var currentClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        });
        using var otherClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        });

        var currentToken = await LoginAndGetAccessTokenAsync(currentClient, "anna@example.com", "OldPassword123!");
        _ = await LoginAndGetAccessTokenAsync(otherClient, "anna@example.com", "OldPassword123!");

        var changeResponse = await PostWithOriginAsync(
            currentClient,
            "/api/auth/change-password",
            new { currentPassword = "OldPassword123!", newPassword = "NewPassword123!" },
            currentToken);
        Assert.Equal(HttpStatusCode.NoContent, changeResponse.StatusCode);

        // Current client's refresh session remains valid
        var currentRefreshResponse = await PostWithOriginAsync(currentClient, "/api/auth/refresh", new { });
        Assert.Equal(HttpStatusCode.OK, currentRefreshResponse.StatusCode);

        // Other client's refresh session was revoked
        var otherRefreshResponse = await PostWithOriginAsync(otherClient, "/api/auth/refresh", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, otherRefreshResponse.StatusCode);

        // Old password no longer works, new password works
        var oldLoginResponse = await PostWithOriginAsync(
            otherClient,
            "/api/auth/login",
            new { email = "anna@example.com", password = "OldPassword123!" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLoginResponse.StatusCode);

        var newLoginResponse = await PostWithOriginAsync(
            otherClient,
            "/api/auth/login",
            new { email = "anna@example.com", password = "NewPassword123!" });
        Assert.Equal(HttpStatusCode.OK, newLoginResponse.StatusCode);
    }

    private static async Task<string> LoginAndGetAccessTokenAsync(HttpClient client, string email, string password)
    {
        var response = await PostWithOriginAsync(client, "/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        return payload.GetProperty("accessToken").GetString()!;
    }

    private static Task<HttpResponseMessage> PostWithOriginAsync(
        HttpClient client,
        string url,
        object body,
        string? accessToken = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Origin", TrustedOrigin);
        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    private static async Task<SqliteConnection> CreateSqliteConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<HrAssistantDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new HrAssistantDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return connection;
    }

    private static async Task SeedUserAsync(IServiceProvider services, string email, string password)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
        var now = DateTimeOffset.UtcNow;

        if (!await db.AccessRoles.AnyAsync(role => role.Code == "HR"))
        {
            db.AccessRoles.Add(new AccessRole
            {
                Code = "HR",
                Name = "HR",
                Permissions = ["analytics.execute", "reports.share"]
            });
        }

        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = "Анна Иванова",
            Role = "HR",
            Status = "active",
            EmailConfirmedAt = now,
            CreatedAt = now
        };
        account.PasswordHash = hasher.HashPassword(account, password);
        db.UserAccounts.Add(account);
        await db.SaveChangesAsync();
    }

    private sealed class TestWebApplicationFactory(SqliteConnection connection)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Application"] = "Data Source=:memory:",
                    ["Identity:Issuer"] = "metron-test",
                    ["Identity:Audience"] = "metron-test",
                    ["Identity:SigningKey"] = TestSigningKey,
                    ["Identity:AllowedOrigins:0"] = TrustedOrigin
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<HrAssistantDbContext>>();
                services.RemoveAll<DbContextOptions<HrAssistantDbContext>>();
                services.RemoveAll<HrAssistantDbContext>();
                services.AddDbContext<HrAssistantDbContext>(options => options.UseSqlite(connection));

                services.RemoveAll<IAiAgent>();
                services.AddSingleton<IAiAgent, DummyAiAgent>();

                services.RemoveAll<IAnalyticsQueryRunner>();
                services.AddSingleton<IAnalyticsQueryRunner, DummyAnalyticsQueryRunner>();
            });
        }
    }

    private sealed class DummyAiAgent : IAiAgent
    {
        public Task<AiAgentResult> AskAsync(string question, IReadOnlyList<ConversationTurn> history, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public IAsyncEnumerable<AgentStreamEvent> StreamAsync(string question, IReadOnlyList<ConversationTurn> history, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class DummyAnalyticsQueryRunner : IAnalyticsQueryRunner
    {
        public Task<QueryDataSet> ExecuteAsync(string sourceId, string planJson, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
