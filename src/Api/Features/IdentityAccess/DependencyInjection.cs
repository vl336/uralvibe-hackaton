using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Configs;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.IdentityAccess.Repositories;
using HrAssistant.Features.IdentityAccess.Services;
using HrAssistant.Features.IdentityAccess.Validation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HrAssistant.Features.IdentityAccess;

internal static class DependencyInjection
{
    internal static IServiceCollection AddIdentityAccess(this IServiceCollection services)
    {
        services.AddOptions<IdentityConfig>()
            .BindConfiguration("Identity")
            .Validate(config => config.IsValid(), "Некорректная конфигурация Identity.")
            .ValidateOnStart();
        services.AddOptions<SmtpConfig>()
            .BindConfiguration("Smtp")
            .Validate(config => config.IsValid(), "Некорректная конфигурация SMTP.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<IdentityConfig>>((options, configOptions) =>
            {
                var config = configOptions.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = config.Issuer,
                    ValidateAudience = true,
                    ValidAudience = config.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Sub
                };
                options.EventsType = typeof(AccountAuthenticationEvents);
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
            options.AddPolicy(IdentityPolicies.Analytics, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(IdentityPolicies.PermissionClaim, AccessRoleCatalog.ExecuteAnalytics));
            options.AddPolicy(IdentityPolicies.ViewUsage, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(IdentityPolicies.ViewUsage, bool.TrueString));
        });
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("identity", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
            options.AddPolicy("password-reset", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });
        services.AddScoped<AnalyticsAccessProvider>();
        services.AddScoped<IAnalyticsAccessProvider>(provider => provider.GetRequiredService<AnalyticsAccessProvider>());
        services.AddScoped<AccountAuthenticationEvents>();
        services.AddScoped<IIdentityRepository, IdentityRepository>();
        services.AddScoped<IAccessRepository, AccessRepository>();
        services.AddValidatorsFromAssemblyContaining<ReplaceUserRoleCommandValidator>(includeInternalTypes: true);
        services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddScoped<TokenIssuer>();
        services.AddScoped<IEmailSender, MailKitEmailSender>();
        services.AddSingleton<EmailDispatchQueue>();
        services.AddSingleton<IPasswordResetEmailQueue>(provider => provider.GetRequiredService<EmailDispatchQueue>());
        services.AddSingleton<IEmailConfirmationQueue>(provider => provider.GetRequiredService<EmailDispatchQueue>());
        services.AddHostedService<EmailDispatchWorker>();
        return services;
    }
}
