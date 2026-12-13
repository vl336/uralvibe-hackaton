using HrAssistant.Data.Contexts;
using HrAssistant.Features.Usage.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Usage.Repositories;

internal sealed class UsageRepository(HrAssistantDbContext db)
{
    public IAsyncEnumerable<PersonalUsageSample> StreamPersonalRuns(Guid ownerId) =>
        (from conversation in db.Conversations.AsNoTracking()
         where conversation.OwnerId == ownerId
         join run in db.AnalyticsRuns on conversation.Id equals run.ConversationId
         where run.Status == "completed"
         select new PersonalUsageSample(run.StartedAt, (long)(run.InputTokens ?? 0) + (run.OutputTokens ?? 0)))
        .AsAsyncEnumerable();

    public Task<List<UsageSample>> ListAsync(
        DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken)
    {
        // Оригинал мог быть создан до начала периода. У повторов берём только его оценку.
        var samples =
            from run in db.AnalyticsRuns.AsNoTracking()
            where run.StartedAt >= start && run.StartedAt < end
            join original in db.AnalyticsRuns on run.CachedFromRunId equals original.Id into originals
            from source in originals.DefaultIfEmpty()
            select new UsageSample(
                run.Status, run.Topic, run.CacheHit, run.TypicalQuestionId != null, run.DurationMs,
                run.LlmCalls, run.JudgeCalls, run.InputTokens, run.OutputTokens, run.Cost, run.CostUnit,
                run.CacheHit ? source == null ? null : source.IsCorrect : run.IsCorrect,
                run.CacheHit ? source == null || source.JudgeFinishedAt != null : run.JudgeFinishedAt != null);
        return samples.ToListAsync(cancellationToken);
    }
}
