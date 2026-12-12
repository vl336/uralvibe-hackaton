namespace HrAssistant.Features.IdentityAccess.Services;

internal interface IEmailSender
{
    Task SendPasswordResetAsync(
        string recipientEmail,
        string recipientName,
        string resetToken,
        int expiresInMinutes,
        CancellationToken cancellationToken);
}
