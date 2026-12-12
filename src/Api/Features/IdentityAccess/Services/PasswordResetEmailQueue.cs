using System.Threading.Channels;

namespace HrAssistant.Features.IdentityAccess.Services;

internal sealed record PasswordResetEmailJob(
    string RecipientEmail,
    string RecipientName,
    string ResetToken,
    int ExpiresInMinutes);

internal interface IPasswordResetEmailQueue
{
    bool TryEnqueue(PasswordResetEmailJob job);
}

internal sealed class PasswordResetEmailQueue(ILogger<PasswordResetEmailQueue> logger)
    : IPasswordResetEmailQueue
{
    private readonly Channel<PasswordResetEmailJob> channel = Channel.CreateBounded<PasswordResetEmailJob>(
        new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true
        });

    public bool TryEnqueue(PasswordResetEmailJob job)
    {
        if (channel.Writer.TryWrite(job))
        {
            return true;
        }

        logger.LogWarning("Очередь писем сброса пароля переполнена; задача отклонена.");
        return false;
    }

    internal ChannelReader<PasswordResetEmailJob> Reader => channel.Reader;
}

internal sealed class PasswordResetEmailWorker(
    PasswordResetEmailQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<PasswordResetEmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
                    await sender.SendPasswordResetAsync(
                        job.RecipientEmail,
                        job.RecipientName,
                        job.ResetToken,
                        job.ExpiresInMinutes,
                        stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Не удалось отправить письмо для сброса пароля.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
