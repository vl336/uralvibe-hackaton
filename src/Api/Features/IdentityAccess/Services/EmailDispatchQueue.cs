using System.Threading.Channels;

namespace HrAssistant.Features.IdentityAccess.Services;

internal abstract record EmailJob;

internal sealed record PasswordResetEmailJob(
    string RecipientEmail,
    string RecipientName,
    string ResetToken,
    int ExpiresInMinutes) : EmailJob;

internal sealed record EmailConfirmationEmailJob(
    string RecipientEmail,
    string RecipientName,
    string ConfirmationToken,
    int ExpiresInHours) : EmailJob;

internal interface IPasswordResetEmailQueue
{
    bool TryEnqueue(PasswordResetEmailJob job);
}

internal interface IEmailConfirmationQueue
{
    bool TryEnqueue(EmailConfirmationEmailJob job);
}

internal sealed class EmailDispatchQueue(ILogger<EmailDispatchQueue> logger)
    : IPasswordResetEmailQueue, IEmailConfirmationQueue
{
    private readonly Channel<EmailJob> channel = Channel.CreateBounded<EmailJob>(
        new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true
        });

    public bool TryEnqueue(PasswordResetEmailJob job) => Enqueue(job);

    public bool TryEnqueue(EmailConfirmationEmailJob job) => Enqueue(job);

    internal ChannelReader<EmailJob> Reader => channel.Reader;

    private bool Enqueue(EmailJob job)
    {
        if (channel.Writer.TryWrite(job))
        {
            return true;
        }

        logger.LogWarning("Очередь отправки писем переполнена; задача отклонена.");
        return false;
    }
}

internal sealed class EmailDispatchWorker(
    EmailDispatchQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<EmailDispatchWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await DispatchWithRetryAsync(job, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Не удалось отправить письмо после повторных попыток.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task DispatchWithRetryAsync(EmailJob job, CancellationToken stoppingToken)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                switch (job)
                {
                    case PasswordResetEmailJob resetJob:
                        await sender.SendPasswordResetAsync(
                            resetJob.RecipientEmail,
                            resetJob.RecipientName,
                            resetJob.ResetToken,
                            resetJob.ExpiresInMinutes,
                            stoppingToken);
                        break;
                    case EmailConfirmationEmailJob confirmJob:
                        await sender.SendEmailConfirmationAsync(
                            confirmJob.RecipientEmail,
                            confirmJob.RecipientName,
                            confirmJob.ConfirmationToken,
                            confirmJob.ExpiresInHours,
                            stoppingToken);
                        break;
                }
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (attempt < maxAttempts)
            {
                logger.LogWarning(exception, "Ошибка отправки письма (попытка {Attempt} из {MaxAttempts}); повтор.", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(attempt), stoppingToken);
            }
        }
    }
}
