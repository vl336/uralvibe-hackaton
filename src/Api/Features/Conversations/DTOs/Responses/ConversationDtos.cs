namespace HrAssistant.Features.Conversations.DTOs.Responses;

public sealed record ConversationSummaryDto(
    string Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ConversationDetailDto(
    string Id,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ConversationMessageDto> Messages);

public sealed record ConversationMessageDto(
    string Id,
    long SequenceNo,
    string Role,
    string Content,
    bool NeedsClarification,
    DateTimeOffset CreatedAt,
    string? RunId,
    string? ReportId);
