namespace HrAssistant.Features.IdentityAccess.Services;

internal interface IEmailSender
{
    Task SendPasswordResetAsync(
        string recipientEmail,
        string recipientName,
        string resetToken,
        int expiresInMinutes,
        CancellationToken cancellationToken);

    Task SendEmailConfirmationAsync(
        string recipientEmail,
        string recipientName,
        string confirmationToken,
        int expiresInHours,
        CancellationToken cancellationToken);
}
