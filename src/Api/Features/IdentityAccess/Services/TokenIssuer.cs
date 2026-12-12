using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using HrAssistant.Features.IdentityAccess.Configs;
using HrAssistant.Features.IdentityAccess.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HrAssistant.Features.IdentityAccess.Services;

internal sealed class TokenIssuer(IOptions<IdentityConfig> options)
{
    private readonly IdentityConfig config = options.Value;

    public (string Token, NewRefreshSession Session) CreateRefreshSession()
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        var now = DateTimeOffset.UtcNow;
        return (token, new NewRefreshSession(HashRefreshToken(token), now, now.AddDays(config.RefreshTokenDays)));
    }

    public IssuedTokens Issue(Guid userId, string refreshToken, NewRefreshSession session)
    {
        var expiresAt = session.CreatedAt.AddMinutes(config.AccessTokenMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            config.Issuer,
            config.Audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ],
            session.CreatedAt.UtcDateTime,
            expiresAt.UtcDateTime,
            credentials);

        return new IssuedTokens(
            new JwtSecurityTokenHandler().WriteToken(token),
            refreshToken,
            config.AccessTokenMinutes * 60,
            session.ExpiresAt);
    }

    public static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
