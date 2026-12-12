using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Services;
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

public sealed class PasswordResetTests
{
    private const string TestSigningKey = "test-signing-key-with-at-least-32-bytes-length";
    private const string TrustedOrigin = "https://localhost:5173";

    [Fact]
    public async Task ForgotPassword_Returns403_WhenOriginNotAllowed()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/forgot-password")
        {
            Content = JsonContent.Create(new { email = "user@example.com" })
        };
        request.Headers.Add("Origin", "https://evil.example");

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_Returns202_ForUnknownEmail_WithoutSendingEmail()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        var response = await PostWithOriginAsync(client, "/api/auth/forgot-password", new { email = "missing@example.com" });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        await Task.Delay(100);
        Assert.Empty(factory.EmailSender.Sent);
    }

    [Fact]
    public async Task ForgotPassword_EnqueuesEmail_AndRespectsCooldown()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        await SeedUserAsync(factory.Services, "anna@example.com", "OldPassword123!");
        using var client = factory.CreateClient();

        var firstResponse = await PostWithOriginAsync(client, "/api/auth/forgot-password", new { email = "  anna@example.com " });
        Assert.Equal(HttpStatusCode.Accepted, firstResponse.StatusCode);

        var sentEmail = await WaitForSentEmailAsync(factory.EmailSender);
        Assert.Equal("anna@example.com", sentEmail.Email);
        Assert.Equal(30, sentEmail.ExpiresInMinutes);
        Assert.False(string.IsNullOrWhiteSpace(sentEmail.Token));

        var secondResponse = await PostWithOriginAsync(client, "/api/auth/forgot-password", new { email = "anna@example.com" });
        Assert.Equal(HttpStatusCode.Accepted, secondResponse.StatusCode);

        await Task.Delay(100);
        Assert.Single(factory.EmailSender.Sent);
    }

    [Fact]
    public async Task ResetPassword_UpdatesPassword_RevokesRefreshSessions_AndRejectsReuse()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        var userId = await SeedUserAsync(factory.Services, "anna@example.com", "OldPassword123!");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        var loginResponse = await PostWithOriginAsync(client, "/api/auth/login", new
        {
            email = "anna@example.com",
            password = "OldPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var refreshCookie = loginResponse.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("__Host-hr_refresh="));

        var forgotResponse = await PostWithOriginAsync(client, "/api/auth/forgot-password", new { email = "anna@example.com" });
        Assert.Equal(HttpStatusCode.Accepted, forgotResponse.StatusCode);
        var sentEmail = await WaitForSentEmailAsync(factory.EmailSender);

        var resetResponse = await PostWithOriginAsync(client, "/api/auth/reset-password", new
        {
            token = sentEmail.Token,
            newPassword = "NewStrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.NoContent, resetResponse.StatusCode);

        // Reuse must fail
        var reuseResponse = await PostWithOriginAsync(client, "/api/auth/reset-password", new
        {
            token = sentEmail.Token,
            newPassword = "AnotherPassword123!"
        });
        Assert.Equal(HttpStatusCode.BadRequest, reuseResponse.StatusCode);
        var reuseJson = await reuseResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_OR_EXPIRED_RESET_TOKEN", reuseJson.GetProperty("code").GetString());

        // Old refresh session must be revoked
        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh");
        refreshRequest.Headers.Add("Origin", TrustedOrigin);
        refreshRequest.Headers.Add("Cookie", refreshCookie.Split(';')[0]);
        var refreshResponse = await client.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);

        // Old password must fail, new password must succeed
        var oldLogin = await PostWithOriginAsync(client, "/api/auth/login", new
        {
            email = "anna@example.com",
            password = "OldPassword123!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await PostWithOriginAsync(client, "/api/auth/login", new
        {
            email = "anna@example.com",
            password = "NewStrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var activeSessions = await db.RefreshSessions.CountAsync(s => s.UserId == userId && s.RevokedAt == null);
        Assert.Equal(1, activeSessions);
    }

    [Fact]
    public async Task ResetPassword_Returns400_WhenTokenExpired()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        var fakeTime = new MutableTimeProvider(new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));
        using var factory = new TestWebApplicationFactory(connection, fakeTime);
        await SeedUserAsync(factory.Services, "anna@example.com", "OldPassword123!");
        using var client = factory.CreateClient();

        var forgotResponse = await PostWithOriginAsync(client, "/api/auth/forgot-password", new { email = "anna@example.com" });
        Assert.Equal(HttpStatusCode.Accepted, forgotResponse.StatusCode);
        var sentEmail = await WaitForSentEmailAsync(factory.EmailSender);

        fakeTime.Advance(TimeSpan.FromMinutes(31));

        var resetResponse = await PostWithOriginAsync(client, "/api/auth/reset-password", new
        {
            token = sentEmail.Token,
            newPassword = "NewStrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.BadRequest, resetResponse.StatusCode);
        var body = await resetResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_OR_EXPIRED_RESET_TOKEN", body.GetProperty("code").GetString());
    }

    private static Task<HttpResponseMessage> PostWithOriginAsync(HttpClient client, string url, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Origin", TrustedOrigin);
        return client.SendAsync(request);
    }

    private static async Task<SentPasswordResetEmail> WaitForSentEmailAsync(FakeEmailSender sender)
    {
        for (var i = 0; i < 40; i++)
        {
            if (sender.Sent.TryPeek(out var email))
            {
                return email;
            }
            await Task.Delay(25);
        }

        throw new TimeoutException("Письмо сброса пароля не было отправлено в течение 1 секунды.");
    }

    private static async Task<Guid> SeedUserAsync(IServiceProvider services, string email, string password)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HrAssistantDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<UserAccount>>();
        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = "Анна Иванова",
            Role = "user",
            Status = "active",
            CreatedAt = DateTimeOffset.UtcNow,
            EmailConfirmedAt = DateTimeOffset.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.UserAccounts.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    private static async Task<SqliteConnection> CreateSqliteConnectionAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<HrAssistantDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new HrAssistantDbContext(options);
        await context.Database.EnsureCreatedAsync();
        return connection;
    }

    private sealed record SentPasswordResetEmail(string Email, string Name, string Token, int ExpiresInMinutes);

    private sealed class FakeEmailSender : IEmailSender
    {
        public ConcurrentQueue<SentPasswordResetEmail> Sent { get; } = new();

        public Task SendPasswordResetAsync(
            string recipientEmail,
            string recipientName,
            string resetToken,
            int expiresInMinutes,
            CancellationToken cancellationToken)
        {
            Sent.Enqueue(new SentPasswordResetEmail(recipientEmail, recipientName, resetToken, expiresInMinutes));
            return Task.CompletedTask;
        }

        public Task SendEmailConfirmationAsync(
            string recipientEmail,
            string recipientName,
            string confirmationToken,
            int expiresInHours,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MutableTimeProvider(DateTimeOffset initialUtcNow) : TimeProvider
    {
        private DateTimeOffset utcNow = initialUtcNow;
        public override DateTimeOffset GetUtcNow() => utcNow;
        public void Advance(TimeSpan delta) => utcNow = utcNow.Add(delta);
    }

    private sealed class TestWebApplicationFactory(SqliteConnection connection, TimeProvider? customTimeProvider = null)
        : WebApplicationFactory<Program>
    {
        public FakeEmailSender EmailSender { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Application"] = "",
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

                services.RemoveAll<IEmailSender>();
                services.AddScoped<IEmailSender>(_ => EmailSender);

                services.RemoveAll<IAiAgent>();
                services.AddSingleton<IAiAgent, DummyAiAgent>();

                services.RemoveAll<IAnalyticsQueryRunner>();
                services.AddSingleton<IAnalyticsQueryRunner, DummyAnalyticsQueryRunner>();

                if (customTimeProvider is not null)
                {
                    services.RemoveAll<TimeProvider>();
                    services.AddSingleton(customTimeProvider);
                }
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
