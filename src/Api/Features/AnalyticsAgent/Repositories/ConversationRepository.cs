using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Common.Helpers;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HrAssistant.Features.AnalyticsAgent.Repositories;

internal sealed class ConversationRepository(
    HrAssistantDbContext db,
    ICurrentUserContext currentUser,
    IAnswerUsage usage,
    IAnalyticsAccessProvider access) : IReportConversationReader
{
    private const int HistoryLimit = 10;
    private Guid CurrentUserId => Guid.Parse(currentUser.UserId);

    private IQueryable<Conversation> Owned(string scopeKey, bool includeDeleted = false) =>
        db.Conversations.Where(c => c.OwnerId == CurrentUserId && c.AccessScope == scopeKey
            && (includeDeleted || c.DeletedAt == null)
            && !c.Entries.Any(e => e.Result.AccessScope != scopeKey || e.Result.OwnerId != currentUser.UserId));

    public async Task<string?> FindAnswerAsync(Guid conversationId, string resultId, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await Owned(scopeKey).Where(c => c.Id == conversationId)
            .SelectMany(c => c.Entries).Where(e => e.ResultId == resultId && !e.NeedsClarification)
            .Select(e => e.Answer)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ReportConversation?> FindAsync(Guid conversationId, string resultId, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await Owned(scopeKey).Where(c => c.Id == conversationId)
            .SelectMany(c => c.Entries).Where(e => e.ResultId == resultId)
            .Select(e => new ReportConversation(e.ConversationId, currentUser.CanViewSql ? e.ExecutedSql : Array.Empty<string>()))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<List<ConversationEntry>> GetDashboardEntriesAsync(
        Guid conversationId, string[]? resultIds, bool includeDeleted, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var conversation = Owned(scopeKey, includeDeleted).Where(c => c.Id == conversationId);
        if (!await conversation.AnyAsync(cancellationToken))
        {
            throw new AgentException("Диалог не найден.", 404);
        }

        var entries = conversation.SelectMany(c => c.Entries).Where(entry => !entry.NeedsClarification);
        if (resultIds is not null)
        {
            entries = entries.Where(entry => resultIds.Contains(entry.ResultId));
        }

        return await entries.AsNoTracking().AsSplitQuery().OrderBy(entry => entry.Position)
            .Include(entry => entry.Result).ThenInclude(result => result.ResultCharts)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ConversationSummaryResponse>> ListAsync(
        int offset, int limit, bool archived, string? search, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var query = Owned(scopeKey).Where(c => c.IsArchived == archived && c.Entries.Any());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLowerInvariant();
            query = query.Where(c => (c.Title != null && c.Title.ToLower().Contains(text))
                || c.Entries.Any(entry => entry.Question.ToLower().Contains(text)));
        }

        return await query.OrderByDescending(c => c.UpdatedAt).ThenBy(c => c.Id)
            .Skip(offset).Take(limit)
            .Select(c => new ConversationSummaryResponse(c.Id,
                c.Entries.OrderBy(entry => entry.Position).Select(entry => entry.Question).First(),
                c.UpdatedAt, c.Title))
            .ToListAsync(cancellationToken);
    }

    public async Task<Conversation?> GetAsync(
        Guid id, int? beforePosition, int limit, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var conversation = await Owned(scopeKey).AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        var entries = await db.ConversationEntries.AsNoTracking().AsSplitQuery()
            .Where(entry => entry.ConversationId == id && (beforePosition == null || entry.Position < beforePosition))
            .OrderByDescending(entry => entry.Position).Take(limit)
            .Include(entry => entry.Result).ThenInclude(result => result.ResultCharts)
            .ToListAsync(cancellationToken);
        foreach (var entry in entries)
        {
            conversation.Entries.Add(entry);
        }

        return conversation;
    }

    public async Task<bool> RenameAsync(Guid id, string title, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var updated = await Owned(scopeKey).Where(c => c.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.Title, title), cancellationToken);
        return updated > 0;
    }

    public async Task<bool> SetArchivedAsync(Guid id, bool archived, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var updated = await Owned(scopeKey).Where(c => c.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.IsArchived, archived), cancellationToken);
        return updated > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        var deletedAt = DateTimeOffset.UtcNow;
        var updated = await Owned(scopeKey).Where(c => c.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.DeletedAt, deletedAt), cancellationToken);
        return updated > 0;
    }

    public async Task<Dictionary<string, string>> GetReportIdsByResultIdsAsync(
        IEnumerable<string> resultIds, CancellationToken cancellationToken)
    {
        var ids = resultIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToArray();
        if (ids.Length == 0)
        {
            return [];
        }

        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await db.Reports.AsNoTracking()
            .Where(report => report.OwnerId == currentUser.UserId && report.AccessScope == scopeKey
                && report.ResultId != null && ids.Contains(report.ResultId))
            .Select(report => new { ResultId = report.ResultId ?? string.Empty, report.Id })
            .ToDictionaryAsync(item => item.ResultId, item => item.Id, cancellationToken);
    }

    public async Task<Conversation?> OpenAsync(Guid? conversationId, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        if (conversationId is { } id)
        {
            var conversation = await Owned(scopeKey)
                .Include(c => c.Entries.OrderByDescending(entry => entry.Position).Take(HistoryLimit))
                .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (conversation is not null)
            {
                return conversation;
            }

            if (await db.Conversations.AnyAsync(c => c.Id == id, cancellationToken))
            {
                return null;
            }
        }

        var created = new Conversation
        {
            Id = conversationId ?? Guid.NewGuid(),
            OwnerId = CurrentUserId,
            AccessScope = scopeKey
        };
        db.Conversations.Add(created);
        return created;
    }

    public async Task<IReadOnlyList<ConversationTurn>> CacheContextAsync(
        Conversation conversation, string question, IReadOnlyList<ConversationTurn> history, CancellationToken token)
    {
        // Повтор после уточнения должен сохранить сам вопрос агента в ключе.
        var last = conversation.Entries.MaxBy(entry => entry.Position);
        if (history.Count == 0 || last is null || last.NeedsClarification)
        {
            return history;
        }

        // Если повторы сдвинули окно истории, восстанавливаем контекст перед первым из них.
        var end = last.Position;
        var normalized = QuestionNormalizer.Normalize(question);
        while (history.Count > 0)
        {
            var count = history.Count;
            while (count > 0 && QuestionNormalizer.Normalize(history[count - 1].Question) == normalized)
            {
                count--;
            }

            if (count == history.Count) return history;
            if (end <= HistoryLimit) return history.Take(count).ToArray();

            end -= history.Count - count;
            var previous = await db.ConversationEntries
                .Where(entry => entry.ConversationId == conversation.Id && entry.Position <= end)
                .OrderByDescending(entry => entry.Position).Take(HistoryLimit)
                .Select(entry => new ConversationTurn(entry.Question, entry.Answer, entry.NeedsClarification))
                .ToListAsync(token);
            previous.Reverse();
            history = previous;
        }

        return history;
    }

    public async Task<AnalyticsRun> StartRunAsync(
        Conversation conversation, DateTimeOffset startedAt, string? typicalId, string topic, CancellationToken cancellationToken)
    {
        var run = new AnalyticsRun
        {
            Id = $"run_{Guid.NewGuid():N}",
            ConversationId = conversation.Id,
            Status = "running",
            Topic = topic,
            StartedAt = startedAt,
            TypicalQuestionId = typicalId
        };
        db.AnalyticsRuns.Add(run);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "conversations_pkey" })
        {
            throw new AgentException("Диалог уже изменился. Обновите историю и повторите вопрос.", 409, exception);
        }

        return run;
    }

    public ModelUsage Finish(AnalyticsRun run)
    {
        var measured = usage.Snapshot();
        run.FinishedAt = DateTimeOffset.UtcNow;
        run.DurationMs = Math.Max(0, (long)(run.FinishedAt.Value - run.StartedAt).TotalMilliseconds);
        run.LlmCalls = measured.LlmCalls;
        run.InputTokens = measured.InputTokens;
        run.OutputTokens = measured.OutputTokens;
        run.Cost = measured.Cost;
        run.CostUnit = measured.CostUnit;
        run.CostLimit = measured.CostLimit;
        return measured;
    }

    public Task FinishUnsuccessfulRunAsync(
        AnalyticsRun run, string status, string? error, CancellationToken cancellationToken)
    {
        Finish(run);
        // При откате сохранения ответа в трекере могут остаться его сущности.
        return db.AnalyticsRuns.Where(stored => stored.Id == run.Id && stored.Status == "running")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.Status, status)
                .SetProperty(r => r.ErrorMessage, error)
                .SetProperty(r => r.FinishedAt, run.FinishedAt)
                .SetProperty(r => r.DurationMs, run.DurationMs)
                .SetProperty(r => r.LlmCalls, run.LlmCalls)
                .SetProperty(r => r.InputTokens, run.InputTokens)
                .SetProperty(r => r.OutputTokens, run.OutputTokens)
                .SetProperty(r => r.Cost, run.Cost)
                .SetProperty(r => r.CostUnit, run.CostUnit)
                .SetProperty(r => r.CostLimit, run.CostLimit), cancellationToken);
    }

    public async Task AppendAsync(Conversation conversation, ConversationEntry entry, CancellationToken cancellationToken)
    {
        conversation.UpdatedAt = DateTimeOffset.UtcNow;
        entry.Position = (conversation.Entries.Max(previous => (int?)previous.Position) ?? 0) + 1;
        conversation.Entries.Add(entry);
        try
        {
            // Уникальная позиция защищает от двух ответов на один снимок истории без блокировки БД на время генерации.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "conversations_pkey" or "conversation_entries_pkey" })
        {
            throw new AgentException("Диалог уже изменился. Обновите историю и повторите вопрос.", 409, exception);
        }
    }
}
