namespace HrAssistant.Api.Features.Common.Contracts;

internal interface IReportConversationReader
{
    Task<ReportConversation?> FindAsync(Guid conversationId, string resultId, CancellationToken cancellationToken);
}

internal sealed record ReportConversation(Guid Id, string[] ExecutedSql);
