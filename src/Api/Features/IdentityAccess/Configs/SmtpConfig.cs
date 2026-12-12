using System.Net.Mail;
using MailKit.Security;

namespace HrAssistant.Features.IdentityAccess.Configs;

public enum SmtpSecurityMode
{
    None,
    StartTls,
    SslOnConnect,
    Auto
}

public sealed class SmtpConfig
{
    public bool Enabled { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public SmtpSecurityMode SecurityMode { get; set; } = SmtpSecurityMode.StartTls;
    public int TimeoutSeconds { get; set; } = 15;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "Metron";
    public string FrontendBaseUrl { get; set; } = string.Empty;

    public SecureSocketOptions ToSecureSocketOptions() => SecurityMode switch
    {
        SmtpSecurityMode.None => SecureSocketOptions.None,
        SmtpSecurityMode.StartTls => SecureSocketOptions.StartTls,
        SmtpSecurityMode.SslOnConnect => SecureSocketOptions.SslOnConnect,
        SmtpSecurityMode.Auto => SecureSocketOptions.Auto,
        _ => SecureSocketOptions.StartTls
    };

    public bool IsValid()
    {
        if (!Enabled)
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(Host)
            && Port is >= 1 and <= 65535
            && Enum.IsDefined(SecurityMode)
            && TimeoutSeconds is >= 1 and <= 120
            && IsValidEmail(FromAddress)
            && !string.IsNullOrWhiteSpace(FromName)
            && IsValidFrontendBaseUrl(FrontendBaseUrl);
    }

    private static bool IsValidEmail(string value) =>
        !string.IsNullOrWhiteSpace(value) && MailAddress.TryCreate(value, out _);

    private static bool IsValidFrontendBaseUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.UserInfo.Length == 0
        && string.IsNullOrEmpty(uri.Query)
        && string.IsNullOrEmpty(uri.Fragment);
}
