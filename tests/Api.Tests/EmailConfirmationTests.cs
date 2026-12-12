using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Api.Tests;

public sealed class EmailConfirmationTests
{
    private const string TestSigningKey = "test-signing-key-with-at-least-32-bytes-length";
    private const string TrustedOrigin = "https://localhost:5173";

    [Fact]
    public async Task ConfirmEmail_Returns403_WhenOriginNotAllowed()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/confirm-email")
        {
            Content = JsonContent.Create(new { token = "some-token" })
        };
        request.Headers.Add("Origin", "https://evil.example");

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Register_SendsConfirmationEmail_AndBlocksLoginUntilConfirmed()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        var registerResponse = await PostWithOriginAsync(client, "/api/auth/register", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!",
            name = "Анна Иванова"
        });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var sentEmail = await WaitForSentEmailAsync(factory.EmailSender);
        Assert.Equal("anna@example.com", sentEmail.Email);
        Assert.Equal(24, sentEmail.ExpiresInHours);
        Assert.False(string.IsNullOrWhiteSpace(sentEmail.Token));

        var loginBeforeConfirm = await PostWithOriginAsync(client, "/api/auth/login", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.Forbidden, loginBeforeConfirm.StatusCode);
        var problem = await loginBeforeConfirm.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("EMAIL_NOT_CONFIRMED", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ConfirmEmail_ActivatesLogin_AndRejectsReusedToken()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        await PostWithOriginAsync(client, "/api/auth/register", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!",
            name = "Анна Иванова"
        });
        var sentEmail = await WaitForSentEmailAsync(factory.EmailSender);

        var confirmResponse = await PostWithOriginAsync(client, "/api/auth/confirm-email", new
        {
            token = sentEmail.Token
        });
        Assert.Equal(HttpStatusCode.NoContent, confirmResponse.StatusCode);

        var loginResponse = await PostWithOriginAsync(client, "/api/auth/login", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var reuseResponse = await PostWithOriginAsync(client, "/api/auth/confirm-email", new
        {
            token = sentEmail.Token
        });
        Assert.Equal(HttpStatusCode.BadRequest, reuseResponse.StatusCode);
        var problem = await reuseResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_OR_EXPIRED_CONFIRMATION_TOKEN", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ConfirmEmail_RejectsExpiredToken()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero));
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection, timeProvider);
        using var client = factory.CreateClient();

        await PostWithOriginAsync(client, "/api/auth/register", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!",
            name = "Анна Иванова"
        });
        var sentEmail = await WaitForSentEmailAsync(factory.EmailSender);

        timeProvider.Advance(TimeSpan.FromHours(25));

        var confirmResponse = await PostWithOriginAsync(client, "/api/auth/confirm-email", new
        {
            token = sentEmail.Token
        });
        Assert.Equal(HttpStatusCode.BadRequest, confirmResponse.StatusCode);
    }

    [Fact]
    public async Task ResendConfirmation_RespectsCooldown_AndInvalidatesPreviousToken()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero));
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection, timeProvider);
        using var client = factory.CreateClient();

        await PostWithOriginAsync(client, "/api/auth/register", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!",
            name = "Анна Иванова"
        });
        var firstEmail = await WaitForSentEmailAsync(factory.EmailSender);

        // Within 60s cooldown: accepted, but no second email sent.
        var cooldownResponse = await PostWithOriginAsync(client, "/api/auth/resend-confirmation", new
        {
            email = "anna@example.com"
        });
        Assert.Equal(HttpStatusCode.Accepted, cooldownResponse.StatusCode);
        await Task.Delay(100);
        Assert.Empty(factory.EmailSender.Sent);

        // After cooldown: new email sent and previous token invalidated.
        timeProvider.Advance(TimeSpan.FromSeconds(65));
        var resendResponse = await PostWithOriginAsync(client, "/api/auth/resend-confirmation", new
        {
            email = "anna@example.com"
        });
        Assert.Equal(HttpStatusCode.Accepted, resendResponse.StatusCode);
        var secondEmail = await WaitForSentEmailAsync(factory.EmailSender);
        Assert.NotEqual(firstEmail.Token, secondEmail.Token);

        var oldTokenResponse = await PostWithOriginAsync(client, "/api/auth/confirm-email", new
        {
            token = firstEmail.Token
        });
        Assert.Equal(HttpStatusCode.BadRequest, oldTokenResponse.StatusCode);

        var newTokenResponse = await PostWithOriginAsync(client, "/api/auth/confirm-email", new
        {
            token = secondEmail.Token
        });
        Assert.Equal(HttpStatusCode.NoContent, newTokenResponse.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_OnUnconfirmedAccount_Returns401()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        await PostWithOriginAsync(client, "/api/auth/register", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!",
            name = "Анна Иванова"
        });
        await WaitForSentEmailAsync(factory.EmailSender);

        var loginResponse = await PostWithOriginAsync(client, "/api/auth/login", new
        {
            email = "anna@example.com",
            password = "WrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
        var problem = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_CREDENTIALS", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task ForgotPassword_DoesNotSendEmail_WhenAccountUnconfirmed()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        await PostWithOriginAsync(client, "/api/auth/register", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!",
            name = "Анна Иванова"
        });
        await WaitForSentEmailAsync(factory.EmailSender);

        var forgotResponse = await PostWithOriginAsync(client, "/api/auth/forgot-password", new
        {
            email = "anna@example.com"
        });
        Assert.Equal(HttpStatusCode.Accepted, forgotResponse.StatusCode);

        await Task.Delay(100);
        Assert.Empty(factory.EmailSender.Sent);
    }

    [Fact]
    public async Task ResendConfirmation_DoesNotSendEmail_WhenAccountAlreadyConfirmed()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 0, 0, 0, TimeSpan.Zero));
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection, timeProvider);
        using var client = factory.CreateClient();

        await PostWithOriginAsync(client, "/api/auth/register", new
        {
            email = "anna@example.com",
            password = "StrongPassword123!",
            name = "Анна Иванова"
        });
        var firstEmail = await WaitForSentEmailAsync(factory.EmailSender);

        var confirmResponse = await PostWithOriginAsync(client, "/api/auth/confirm-email", new
        {
            token = firstEmail.Token
        });
        Assert.Equal(HttpStatusCode.NoContent, confirmResponse.StatusCode);

        timeProvider.Advance(TimeSpan.FromMinutes(5));
        var resendResponse = await PostWithOriginAsync(client, "/api/auth/resend-confirmation", new
        {
            email = "anna@example.com"
        });
        Assert.Equal(HttpStatusCode.Accepted, resendResponse.StatusCode);

        await Task.Delay(100);
        Assert.Empty(factory.EmailSender.Sent);
    }

    [Fact]
    public async Task ConfirmEmail_AndResendConfirmation_Return400_ForInvalidInputs()
    {
        await using var connection = await CreateSqliteConnectionAsync();
        using var factory = new TestWebApplicationFactory(connection);
        using var client = factory.CreateClient();

        var emptyTokenResponse = await PostWithOriginAsync(client, "/api/auth/confirm-email", new
        {
            token = ""
        });
        Assert.Equal(HttpStatusCode.BadRequest, emptyTokenResponse.StatusCode);

        var invalidEmailResponse = await PostWithOriginAsync(client, "/api/auth/resend-confirmation", new
        {
            email = "not-an-email"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidEmailResponse.StatusCode);
    }

    private static async Task<HttpResponseMessage> PostWithOriginAsync(HttpClient client, string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Origin", TrustedOrigin);
        return await client.SendAsync(request);
    }

    private static async Task<SentConfirmationEmail> WaitForSentEmailAsync(FakeEmailSender sender)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < deadline)
        {
            if (sender.Sent.TryDequeue(out var sent))
            {
                return sent;
            }
            await Task.Delay(20);
        }

        throw new TimeoutException("Письмо подтверждения не было отправлено вовремя.");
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

    private sealed record SentConfirmationEmail(string Email, string Name, string Token, int ExpiresInHours);

    private sealed class FakeEmailSender : IEmailSender
    {
        public ConcurrentQueue<SentConfirmationEmail> Sent { get; } = new();

        public Task SendPasswordResetAsync(
            string recipientEmail,
            string recipientName,
            string resetToken,
            int expiresInMinutes,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SendEmailConfirmationAsync(
            string recipientEmail,
            string recipientName,
            string confirmationToken,
            int expiresInHours,
            CancellationToken cancellationToken)
        {
            Sent.Enqueue(new SentConfirmationEmail(recipientEmail, recipientName, confirmationToken, expiresInHours));
            return Task.CompletedTask;
        }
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
