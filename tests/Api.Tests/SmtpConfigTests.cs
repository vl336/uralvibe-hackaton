using HrAssistant.Features.IdentityAccess.Configs;
using MailKit.Security;
using Xunit;

namespace Api.Tests;

public sealed class SmtpConfigTests
{
    [Fact]
    public void IsValid_AllowsEmptyFields_WhenDisabled()
    {
        var config = new SmtpConfig { Enabled = false };
        Assert.True(config.IsValid());
    }

    [Theory]
    [InlineData("smtp.example.com", 587, "no-reply@example.com", "https://metron.example", true)]
    [InlineData("localhost", 1025, "no-reply@example.com", "http://localhost:5173", true)]
    [InlineData("", 587, "no-reply@example.com", "https://metron.example", false)]
    [InlineData("smtp.example.com", 0, "no-reply@example.com", "https://metron.example", false)]
    [InlineData("smtp.example.com", 587, "not-an-email", "https://metron.example", false)]
    [InlineData("smtp.example.com", 587, "no-reply@example.com", "ftp://metron.example", false)]
    [InlineData("smtp.example.com", 587, "no-reply@example.com", "https://metron.example?a=1", false)]
    public void IsValid_ValidatesRequiredFields_WhenEnabled(
        string host, int port, string fromAddress, string frontendBaseUrl, bool expected)
    {
        var config = new SmtpConfig
        {
            Enabled = true,
            Host = host,
            Port = port,
            FromAddress = fromAddress,
            FromName = "Metron",
            FrontendBaseUrl = frontendBaseUrl
        };

        Assert.Equal(expected, config.IsValid());
    }

    [Theory]
    [InlineData(SmtpSecurityMode.None, SecureSocketOptions.None)]
    [InlineData(SmtpSecurityMode.StartTls, SecureSocketOptions.StartTls)]
    [InlineData(SmtpSecurityMode.SslOnConnect, SecureSocketOptions.SslOnConnect)]
    [InlineData(SmtpSecurityMode.Auto, SecureSocketOptions.Auto)]
    public void ToSecureSocketOptions_MapsAllModes(SmtpSecurityMode mode, SecureSocketOptions expected)
    {
        var config = new SmtpConfig { SecurityMode = mode };
        Assert.Equal(expected, config.ToSecureSocketOptions());
    }
}
