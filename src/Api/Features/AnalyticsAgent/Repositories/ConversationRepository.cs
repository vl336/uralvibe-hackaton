using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HrAssistant.Features.AnalyticsAgent.Repositories;

internal sealed class ConversationRepository(
    HrAssistantDbContext db,
    ICurrentUserContext currentUser,
    IAnalyticsAccessProvider access)
{
    private const int HistoryLimit = 10;
    private Guid CurrentUserId => Guid.Parse(currentUser.UserId);

    private IQueryable<Conversation> Owned(string scopeKey) =>
        db.Conversations.Where(c => c.OwnerId == CurrentUserId && c.AccessScope == scopeKey && c.DeletedAt == null
            && !c.Entries.Any(e => e.Result.AccessScope != scopeKey || e.Result.OwnerId != currentUser.UserId));

    public async Task<List<ConversationSummaryResponse>> ListAsync(int offset, int limit, CancellationToken cancellationToken)
    {
        var scopeKey = await access.RequireScopeKeyAsync(cancellationToken);
        return await Owned(scopeKey).Where(c => c.Entries.Any()).OrderByDescending(c => c.UpdatedAt).ThenBy(c => c.Id)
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

        var entries = await db.ConversationEntries.AsNoTracking()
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

    public async Task<AnalyticsRun> StartRunAsync(Conversation conversation, CancellationToken cancellationToken)
    {
        var run = new AnalyticsRun
        {
            Id = $"run_{Guid.NewGuid():N}",
            ConversationId = conversation.Id,
            Status = "running",
            StartedAt = DateTimeOffset.UtcNow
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

    public Task FinishUnsuccessfulRunAsync(
        string runId, string status, string? error, CancellationToken cancellationToken) =>
        db.AnalyticsRuns.Where(run => run.Id == runId && run.Status == "running")
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(run => run.Status, status)
                .SetProperty(run => run.ErrorMessage, error)
                .SetProperty(run => run.FinishedAt, DateTimeOffset.UtcNow), cancellationToken);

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
