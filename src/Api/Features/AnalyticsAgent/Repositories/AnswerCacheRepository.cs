using System.Text.Json;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent.Repositories;

internal sealed class AnswerCacheRepository(
    HrAssistantDbContext db,
    IOptions<AnswerCacheConfig> config,
    ILogger<AnswerCacheRepository> logger,
    IDistributedCache? cache = null)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    private CachedRun? pending;
    private bool unavailable;

    public bool IsEnabled => cache is not null && config.Value.Lifetime > TimeSpan.Zero;

    public async Task<CachedRun?> FindAsync(string key, Conversation conversation, CancellationToken cancellationToken)
    {
        if (cache is null) return null;

        CachedRun? hit;
        try
        {
            var bytes = await cache.GetAsync(key, cancellationToken).WaitAsync(Timeout, cancellationToken);
            if (bytes is null) return null;
            hit = JsonSerializer.Deserialize<CachedRun>(bytes, JsonOptions);
        }
        catch (JsonException)
        {
            logger.LogWarning("Сохранённый ответ повреждён. Агент подготовит новый.");
            return null;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            unavailable = true;
            logger.LogWarning("Кэш ответов недоступен ({ErrorType}).", error.GetType().Name);
            return null;
        }

        if (hit is null || hit.Key != key || !hit.Answer.IsUsable) return null;

        // Redis может пережить удаление исходного запуска или пересоздание базы.
        var owner = conversation.OwnerId.ToString();
        var exists = await db.AnalyticsRuns.AnyAsync(run => run.Id == hit.RunId
            && run.Status == "completed" && !run.CacheHit && run.Result != null
            && run.Result.OwnerId == owner && run.Result.AccessScope == conversation.AccessScope, cancellationToken);
        return exists ? hit : null;
    }

    public void Stage(CachedRun run) => pending = run;

    public async Task PublishAsync(CancellationToken cancellationToken)
    {
        if (cache is null || unavailable || pending is not { } entry || cancellationToken.IsCancellationRequested)
        {
            return;
        }

        pending = null;
        try
        {
            var payload = JsonSerializer.SerializeToUtf8Bytes(entry, JsonOptions);
            var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = config.Value.Lifetime };
            await cache.SetAsync(entry.Key, payload, options, cancellationToken).WaitAsync(Timeout, cancellationToken);
        }
        catch (Exception error)
        {
            // Результат и отчёт уже сохранены. Сбой публикации не меняет статус запуска.
            logger.LogWarning("Не удалось записать ответ в кэш ({ErrorType}).", error.GetType().Name);
        }
    }
}
