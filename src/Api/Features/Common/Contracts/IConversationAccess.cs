namespace HrAssistant.Api.Features.Common.Contracts;

internal interface IConversationAccess
{
    Task<bool> CanReadAsync(Guid conversationId, CancellationToken cancellationToken);
}
