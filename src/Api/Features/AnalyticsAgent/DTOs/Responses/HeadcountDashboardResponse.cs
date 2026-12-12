namespace HrAssistant.Features.AnalyticsAgent.DTOs.Responses;

public sealed record HeadcountDashboardResponse(
    DateOnly ReportDate,
    IReadOnlyList<HeadcountDivisionResponse> Divisions,
    IReadOnlyList<HeadcountMonthResponse> Months);

public sealed record HeadcountDivisionResponse(string Name, long Count);

public sealed record HeadcountMonthResponse(DateOnly Date, long Count);
