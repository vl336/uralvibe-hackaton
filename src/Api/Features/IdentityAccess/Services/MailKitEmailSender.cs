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
    public Task SendPasswordResetAsync(
        string recipientEmail,
        string recipientName,
        string resetToken,
        int expiresInMinutes,
        CancellationToken cancellationToken) =>
        SendTemplateAsync(
            recipientEmail,
            recipientName,
            "/reset-password",
            resetToken,
            "Восстановление пароля в Metron",
            "Мы получили запрос на сброс пароля для вашей учётной записи в",
            "Сбросить пароль",
            $"{expiresInMinutes} мин.",
            "Если вы не запрашивали сброс пароля, просто проигнорируйте это письмо.",
            "сброса пароля",
            cancellationToken);

    public Task SendEmailConfirmationAsync(
        string recipientEmail,
        string recipientName,
        string confirmationToken,
        int expiresInHours,
        CancellationToken cancellationToken) =>
        SendTemplateAsync(
            recipientEmail,
            recipientName,
            "/confirm-email",
            confirmationToken,
            "Подтверждение почты в Metron",
            "Спасибо за регистрацию в",
            "Подтвердить почту",
            $"{expiresInHours} ч.",
            "Если вы не регистрировались в Metron, просто проигнорируйте это письмо.",
            "подтверждения почты",
            cancellationToken);

    private async Task SendTemplateAsync(
        string recipientEmail,
        string recipientName,
        string path,
        string token,
        string subject,
        string introPrefix,
        string buttonLabel,
        string lifetimeLabel,
        string footerNote,
        string logKind,
        CancellationToken cancellationToken)
    {
        var config = configOptions.Value;
        if (!config.Enabled)
        {
            logger.LogWarning("Отправка письма {Kind} пропущена: SMTP отключён в конфигурации.", logKind);
            return;
        }

        var actionUrl = BuildFrontendUrl(config.FrontendBaseUrl, path, token);
        var message = BuildMessage(
            config, recipientEmail, recipientName, subject, introPrefix, actionUrl, buttonLabel, lifetimeLabel, footerNote);
        await SendMimeMessageAsync(config, message, cancellationToken);
    }

    private static async Task SendMimeMessageAsync(
        SmtpConfig config,
        MimeMessage message,
        CancellationToken cancellationToken)
    {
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

    private static string BuildFrontendUrl(string frontendBaseUrl, string path, string token) =>
        $"{frontendBaseUrl.TrimEnd('/')}{path}?token={Uri.EscapeDataString(token)}";

    private static MimeMessage BuildMessage(
        SmtpConfig config,
        string recipientEmail,
        string recipientName,
        string subject,
        string introPrefix,
        string actionUrl,
        string buttonLabel,
        string lifetimeLabel,
        string footerNote)
    {
        var encodedName = WebUtility.HtmlEncode(recipientName);
        var encodedUrl = WebUtility.HtmlEncode(actionUrl);

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(config.FromName, config.FromAddress));
        message.To.Add(new MailboxAddress(recipientName, recipientEmail));
        message.Subject = subject;
        message.Body = new BodyBuilder
        {
            TextBody = $"""
                Здравствуйте, {recipientName}!

                {introPrefix} Metron.
                Перейдите по ссылке (действует {lifetimeLabel}):
                {actionUrl}

                {footerNote}
                """,
            HtmlBody = $"""
                <p>Здравствуйте, {encodedName}!</p>
                <p>{introPrefix} <strong>Metron</strong>.</p>
                <p>
                  <a href="{encodedUrl}" style="display:inline-block;padding:10px 18px;background:#8b1e24;color:#ffffff;text-decoration:none;border-radius:6px;">
                    {buttonLabel}
                  </a>
                </p>
                <p>Ссылка действует <strong>{lifetimeLabel}</strong>. Если кнопка не открывается, скопируйте адрес в браузер:<br>{encodedUrl}</p>
                <p>{footerNote}</p>
                """
        }.ToMessageBody();
        return message;
    }
}
