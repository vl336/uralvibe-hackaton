using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Conversations.Contracts;
using HrAssistant.Features.Conversations.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Conversations.Services;

internal sealed class ConversationService(
    HrAssistantDbContext dbContext,
    TimeProvider timeProvider) : IConversationService
{
    private const int MaxTitleLength = 100;

    public async Task<StartedConversationRun> StartRunAsync(
        string? conversationId,
        string question,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var trimmedQuestion = question.Trim();

        Conversation conversation;
        IReadOnlyList<ConversationTurn> history;
        long nextSequenceNo;

        if (!string.IsNullOrWhiteSpace(conversationId))
        {
            conversation = await dbContext.Conversations
                .FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken)
                ?? throw new ConversationNotFoundException(conversationId);

            if (!string.Equals(conversation.OwnerId, ownerId, StringComparison.Ordinal))
            {
                throw new ConversationAccessDeniedException(conversationId);
            }

            var existingMessages = await dbContext.ConversationMessages
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId)
                .OrderBy(m => m.SequenceNo)
                .ToListAsync(cancellationToken);

            history = BuildHistoryTurns(existingMessages);
            nextSequenceNo = existingMessages.Count > 0 ? existingMessages[^1].SequenceNo + 1 : 1;
            conversation.UpdatedAt = now;
        }
        else
        {
            conversation = new Conversation
            {
                Id = $"cnv_{Guid.NewGuid():N}",
                OwnerId = ownerId,
                Title = BuildTitle(trimmedQuestion),
                CreatedAt = now,
                UpdatedAt = now
            };
            dbContext.Conversations.Add(conversation);
            history = [];
            nextSequenceNo = 1;
        }

        var userMessage = new ConversationMessage
        {
            Id = $"msg_{Guid.NewGuid():N}",
            ConversationId = conversation.Id,
            SequenceNo = nextSequenceNo,
            Role = "user",
            Content = trimmedQuestion,
            NeedsClarification = false,
            CreatedAt = now
        };
        dbContext.ConversationMessages.Add(userMessage);

        var run = new AnalyticsRun
        {
            Id = $"run_{Guid.NewGuid():N}",
            ConversationId = conversation.Id,
            UserMessageId = userMessage.Id,
            Status = "running",
            StartedAt = now
        };
        dbContext.AnalyticsRuns.Add(run);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new StartedConversationRun(conversation.Id, run.Id, history);
    }

    public async Task CompleteRunAsync(
        string runId,
        string assistantContent,
        bool needsClarification,
        string? resultId,
        CancellationToken cancellationToken)
    {
        var run = await dbContext.AnalyticsRuns
            .Include(r => r.Conversation)
            .FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);

        if (run is null)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var maxSeq = await dbContext.ConversationMessages
            .Where(m => m.ConversationId == run.ConversationId)
            .MaxAsync(m => (long?)m.SequenceNo, cancellationToken) ?? 0;

        var assistantMessage = new ConversationMessage
        {
            Id = $"msg_{Guid.NewGuid():N}",
            ConversationId = run.ConversationId,
            SequenceNo = maxSeq + 1,
            Role = "assistant",
            Content = assistantContent,
            NeedsClarification = needsClarification,
            CreatedAt = now
        };
        dbContext.ConversationMessages.Add(assistantMessage);

        run.AssistantMessageId = assistantMessage.Id;
        run.ResultId = resultId;
        run.Status = needsClarification ? "needs_clarification" : "completed";
        run.FinishedAt = now;
        if (run.Conversation is not null)
        {
            run.Conversation.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task FailRunAsync(
        string runId,
        string status,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        var run = await dbContext.AnalyticsRuns
            .FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);

        if (run is null)
        {
            return;
        }

        run.Status = status;
        run.ErrorMessage = errorMessage;
        run.FinishedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyList<ConversationTurn> BuildHistoryTurns(IReadOnlyList<ConversationMessage> messages)
    {
        var turns = new List<ConversationTurn>();
        string? pendingQuestion = null;

        foreach (var message in messages)
        {
            if (message.Role == "user")
            {
                pendingQuestion = message.Content;
            }
            else if (message.Role == "assistant" && pendingQuestion is not null)
            {
                turns.Add(new ConversationTurn(pendingQuestion, message.Content));
                pendingQuestion = null;
            }
        }

        return turns;
    }

    private static string BuildTitle(string question)
    {
        var normalized = string.Join(' ', question.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "Новый диалог";
        }

        return normalized.Length <= MaxTitleLength
            ? normalized
            : normalized[..(MaxTitleLength - 1)].TrimEnd() + "…";
    }
}
