using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Features.Conversations.DTOs.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Conversations.Queries;

public sealed record GetConversationsQuery : IRequest<IReadOnlyList<ConversationSummaryDto>>;

internal sealed class GetConversationsQueryHandler(
    HrAssistantDbContext dbContext,
    ICurrentUserContext currentUser)
    : IRequestHandler<GetConversationsQuery, IReadOnlyList<ConversationSummaryDto>>
{
    public async Task<IReadOnlyList<ConversationSummaryDto>> Handle(
        GetConversationsQuery request,
        CancellationToken cancellationToken)
    {
        var ownerId = currentUser.UserId;
        return await dbContext.Conversations
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId)
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new ConversationSummaryDto(c.Id, c.Title, c.CreatedAt, c.UpdatedAt))
            .ToListAsync(cancellationToken);
    }
}
