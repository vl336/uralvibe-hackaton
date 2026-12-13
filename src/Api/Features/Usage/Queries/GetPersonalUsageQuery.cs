using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Features.Usage.DTOs.Responses;
using HrAssistant.Features.Usage.Repositories;
using MediatR;

namespace HrAssistant.Features.Usage.Queries;

internal sealed record GetPersonalUsageQuery(TimeZoneInfo TimeZone) : IRequest<PersonalUsageResponse>;

internal sealed class GetPersonalUsageHandler(UsageRepository usage, ICurrentUserContext user, TimeProvider clock)
    : IRequestHandler<GetPersonalUsageQuery, PersonalUsageResponse>
{
    public async Task<PersonalUsageResponse> Handle(GetPersonalUsageQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var through = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, query.TimeZone).DateTime);
        var from = through.AddDays(1).AddMonths(-12);
        var days = new Dictionary<DateOnly, PersonalUsageDay>();
        long totalRequests = 0;
        long totalTokens = 0;
        await foreach (var run in usage.StreamPersonalRuns(Guid.Parse(user.UserId)).WithCancellation(cancellationToken))
        {
            if (run.StartedAt > now)
                continue;

            totalRequests++;
            totalTokens += run.Tokens;
            var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(run.StartedAt, query.TimeZone).DateTime);
            if (date < from || date > through)
                continue;

            var day = days.GetValueOrDefault(date) ?? new PersonalUsageDay(date, 0, 0);
            days[date] = day with { Requests = day.Requests + 1, Tokens = day.Tokens + run.Tokens };
        }

        return new PersonalUsageResponse(from, through, totalRequests, totalTokens,
            days.Values.OrderBy(day => day.Date).ToArray());
    }
}
