using HrAssistant.Features.IdentityAccess.Configs;
using Xunit;

namespace Api.Tests;

public sealed class IdentityConfigTests
{
    [Theory]
    [InlineData("https://metron.example", true)]
    [InlineData("https://192.0.2.10", true)]
    [InlineData("http://metron.example", false)]
    [InlineData("https://metron.example/login", false)]
    [InlineData("https://metron.example/?source=login", false)]
    public void IsValid_RequiresAnHttpsOrigin(string origin, bool expected)
    {
        var config = new IdentityConfig
        {
            SigningKey = new string('x', 32),
            AllowedOrigins = [origin]
        };

        Assert.Equal(expected, config.IsValid());
    }
}
