using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Common.Contracts;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Queries;

internal sealed record GetHeadcountDashboardQuery : IRequest<HeadcountDashboardResponse>;

internal sealed class GetHeadcountDashboardHandler(IHeadcountDashboard headcount)
    : IRequestHandler<GetHeadcountDashboardQuery, HeadcountDashboardResponse>
{
    public async Task<HeadcountDashboardResponse> Handle(
        GetHeadcountDashboardQuery request, CancellationToken cancellationToken)
    {
        var result = await headcount.GetAsync(cancellationToken);
        return new HeadcountDashboardResponse(
            result.ReportDate,
            result.Divisions.Select(division => new HeadcountDivisionResponse(division.Name, division.Count)).ToArray(),
            result.Months.Select(month => new HeadcountMonthResponse(month.Date, month.Count)).ToArray());
    }
}
