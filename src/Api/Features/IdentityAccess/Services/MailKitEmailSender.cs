using System.Net;
using HrAssistant.Features.IdentityAccess.Configs;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace HrAssistant.Features.IdentityAccess.Services;

internal sealed class MailKitEmailSender(
    IOptions<SmtpConfig> configOptions,
    ILogger<MailKitEmailSender> logger) : IEmailSender
{
    public async Task SendPasswordResetAsync(
        string recipientEmail,
        string recipientName,
        string resetToken,
        int expiresInMinutes,
        CancellationToken cancellationToken)
    {
        var config = configOptions.Value;
        if (!config.Enabled)
        {
            logger.LogWarning("Отправка письма сброса пароля пропущена: SMTP отключён в конфигурации.");
            return;
        }

        var resetUrl = BuildResetUrl(config.FrontendBaseUrl, resetToken);
        var message = BuildMessage(config, recipientEmail, recipientName, resetUrl, expiresInMinutes);

        using var client = new SmtpClient();
        client.Timeout = config.TimeoutSeconds * 1000;

        await client.ConnectAsync(config.Host, config.Port, config.ToSecureSocketOptions(), cancellationToken);
        if (!string.IsNullOrWhiteSpace(config.Username))
        {
            await client.AuthenticateAsync(config.Username, config.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(new MailKit.SendRequest(message), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }

    private static string BuildResetUrl(string frontendBaseUrl, string resetToken)
    {
        var baseUrl = frontendBaseUrl.TrimEnd('/');
        return $"{baseUrl}/reset-password?token={Uri.EscapeDataString(resetToken)}";
    }

    private static MimeMessage BuildMessage(
        SmtpConfig config,
        string recipientEmail,
        string recipientName,
        string resetUrl,
        int expiresInMinutes)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.FromName, config.FromAddress));
        message.To.Add(new MailboxAddress(recipientName, recipientEmail));
        message.Subject = "Восстановление пароля в Metron";

        var encodedName = WebUtility.HtmlEncode(recipientName);
        var encodedUrl = WebUtility.HtmlEncode(resetUrl);

        var bodyBuilder = new BodyBuilder
        {
            TextBody = $"""
                Здравствуйте, {recipientName}!

                Мы получили запрос на сброс пароля для вашей учётной записи в Metron.
                Чтобы задать новый пароль, перейдите по ссылке (действует {expiresInMinutes} мин.):
                {resetUrl}

                Если вы не запрашивали сброс пароля, просто проигнорируйте это письмо.
                """,
            HtmlBody = $"""
                <p>Здравствуйте, {encodedName}!</p>
                <p>Мы получили запрос на сброс пароля для вашей учётной записи в <strong>Metron</strong>.</p>
                <p>
                  <a href="{encodedUrl}" style="display:inline-block;padding:10px 18px;background:#8b1e24;color:#ffffff;text-decoration:none;border-radius:6px;">
                    Сбросить пароль
                  </a>
                </p>
                <p>Ссылка действует <strong>{expiresInMinutes} мин.</strong> Если кнопка не открывается, скопируйте адрес в браузер:<br>{encodedUrl}</p>
                <p>Если вы не запрашивали сброс пароля, просто проигнорируйте это письмо.</p>
                """
        };

        message.Body = bodyBuilder.ToMessageBody();
        return message;
    }
}
