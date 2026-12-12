using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HrAssistant.Features.AnalyticsAgent.Repositories;

internal sealed class ConversationRepository(HrAssistantDbContext db, LocalWorkspace workspace)
{
    private const int HistoryLimit = 10;

    private IQueryable<Conversation> Owned => db.Conversations.Where(c => c.OwnerId == workspace.UserId);

    public async Task<Conversation?> OpenAsync(Guid? conversationId, CancellationToken cancellationToken)
    {
        if (conversationId is { } id)
        {
            var conversation = await Owned
                .Include(c => c.Entries.OrderByDescending(entry => entry.Position).Take(HistoryLimit))
                .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
            if (conversation is not null || await db.Conversations.AnyAsync(c => c.Id == id, cancellationToken))
            {
                return conversation;
            }
        }

        var created = new Conversation { Id = conversationId ?? Guid.NewGuid(), OwnerId = workspace.UserId };
        db.Conversations.Add(created);
        return created;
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
