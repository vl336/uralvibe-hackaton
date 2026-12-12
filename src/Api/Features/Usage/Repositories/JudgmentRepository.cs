using System.Data;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Usage.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Usage.Repositories;

internal sealed class JudgmentRepository(HrAssistantDbContext db)
{
    private IQueryable<AnalyticsRun> Pending => db.AnalyticsRuns.Where(run =>
        run.Status == "completed" && run.Topic != null && !run.CacheHit && run.CachedFromRunId == null
        && run.ResultId != null && run.IsCorrect == null && run.JudgeCalls == 0);

    public Task<JudgmentCandidate?> NextAsync(CancellationToken cancellationToken) =>
        (from run in Pending
         join entry in db.ConversationEntries on run.ResultId equals entry.ResultId
         join conversation in db.Conversations on run.ConversationId equals conversation.Id
         where entry.ConversationId == conversation.Id && !entry.NeedsClarification
            && conversation.AccessScope != null && entry.Result.AccessScope == conversation.AccessScope
            && entry.Result.OwnerId.ToLower() == conversation.OwnerId.ToString().ToLower()
            && !conversation.Entries.Any(previous => previous.Position < entry.Position
                && (previous.Result.AccessScope != conversation.AccessScope || previous.Result.OwnerId != entry.Result.OwnerId))
         orderby run.StartedAt, run.Id
         select new JudgmentCandidate(
             run.Id, run.ConversationId, entry.Position, entry.Question,
             db.Reports.Where(report => report.ResultId == entry.ResultId
                 && report.OwnerId == entry.Result.OwnerId && report.AccessScope == conversation.AccessScope
                 && report.SourceText != "").Select(report => report.SourceText).FirstOrDefault() ?? entry.Answer))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<List<ConversationTurn>> ContextAsync(JudgmentCandidate candidate, CancellationToken cancellationToken) =>
        db.ConversationEntries
            .Where(entry => entry.ConversationId == candidate.ConversationId && entry.Position < candidate.Position)
            .OrderByDescending(entry => entry.Position).Take(3)
            .Select(entry => new ConversationTurn(entry.Question, entry.Answer, entry.NeedsClarification))
            .ToListAsync(cancellationToken);

    public async Task<bool> TryClaimAsync(
        string runId, DateTimeOffset now, int dailyLimit, CancellationToken cancellationToken)
    {
        // Счётчик и резервирование одного вызова меняются атомарно даже при нескольких экземплярах API.
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var day = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        if (await db.AnalyticsRuns.CountAsync(run => run.JudgeStartedAt >= day, cancellationToken) >= dailyLimit)
        {
            return false;
        }

        var reserved = await Pending.Where(run => run.Id == runId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(run => run.JudgeCalls, 1)
                .SetProperty(run => run.JudgeStartedAt, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return reserved == 1;
    }

    public Task CompleteAsync(string runId, bool? correct, DateTimeOffset finished, CancellationToken cancellationToken) =>
        db.AnalyticsRuns.Where(run => run.Id == runId && run.JudgeFinishedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(run => run.IsCorrect, correct)
                .SetProperty(run => run.JudgeFinishedAt, finished), cancellationToken);

    public Task ExpireAsync(DateTimeOffset deadline, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.AnalyticsRuns.Where(run => run.JudgeStartedAt < deadline && run.JudgeFinishedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(run => run.JudgeFinishedAt, now), cancellationToken);
}
