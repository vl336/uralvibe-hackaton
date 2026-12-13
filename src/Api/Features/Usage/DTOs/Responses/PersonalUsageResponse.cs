namespace HrAssistant.Features.Usage.DTOs.Responses;

public sealed record PersonalUsageResponse(
    DateOnly From, DateOnly Through, long TotalRequests, long TotalTokens, IReadOnlyList<PersonalUsageDay> Days);

public sealed record PersonalUsageDay(DateOnly Date, long Requests, long Tokens);
