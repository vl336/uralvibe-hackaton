using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Conversations.DTOs.Responses;
using HrAssistant.Features.Conversations.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Conversations.Queries;

public sealed record GetConversationByIdQuery(string ConversationId) : IRequest<ConversationDetailDto>;

internal sealed class GetConversationByIdQueryHandler(
    HrAssistantDbContext dbContext,
    ICurrentUserContext currentUser)
    : IRequestHandler<GetConversationByIdQuery, ConversationDetailDto>
{
    public async Task<ConversationDetailDto> Handle(
        GetConversationByIdQuery request,
        CancellationToken cancellationToken)
    {
        var conversation = await dbContext.Conversations
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.ConversationId, cancellationToken)
            ?? throw new ConversationNotFoundException(request.ConversationId);

        if (!string.Equals(conversation.OwnerId, currentUser.UserId, StringComparison.Ordinal))
        {
            throw new ConversationAccessDeniedException(request.ConversationId);
        }

        var messages = await dbContext.ConversationMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversation.Id)
            .OrderBy(m => m.SequenceNo)
            .ToListAsync(cancellationToken);

        var runsByAssistantMsg = await dbContext.AnalyticsRuns
            .AsNoTracking()
            .Where(r => r.ConversationId == conversation.Id && r.AssistantMessageId != null)
            .Select(r => new { r.Id, r.AssistantMessageId, ReportId = r.Report != null ? r.Report.Id : null })
            .ToListAsync(cancellationToken);

        var runLookup = runsByAssistantMsg.ToDictionary(r => r.AssistantMessageId!);

        var messageDtos = messages.Select(m =>
        {
            runLookup.TryGetValue(m.Id, out var run);
            return new ConversationMessageDto(
                m.Id,
                m.SequenceNo,
                m.Role,
                m.Content,
                m.NeedsClarification,
                m.CreatedAt,
                run?.Id,
                run?.ReportId);
        }).ToList();

        return new ConversationDetailDto(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            messageDtos);
    }
}
