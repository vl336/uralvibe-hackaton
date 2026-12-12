namespace HrAssistant.Features.Common.Contracts;

public interface IHeadcountDashboard
{
    Task<HeadcountDashboard> GetAsync(CancellationToken cancellationToken);
}

public sealed record HeadcountDashboard(
    DateOnly ReportDate,
    IReadOnlyList<HeadcountDivision> Divisions,
    IReadOnlyList<HeadcountMonth> Months);

public sealed record HeadcountDivision(string Name, long Count);

public sealed record HeadcountMonth(DateOnly Date, long Count);
