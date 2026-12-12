using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Queries;

internal sealed record GetConversationQuery(Guid ConversationId, int? BeforePosition, int Limit)
    : IRequest<ConversationResponse?>;

internal sealed class GetConversationHandler(ConversationRepository conversations)
    : IRequestHandler<GetConversationQuery, ConversationResponse?>
{
    public async Task<ConversationResponse?> Handle(GetConversationQuery request, CancellationToken cancellationToken)
    {
        var conversation = await conversations.GetAsync(
            request.ConversationId, request.BeforePosition, request.Limit, cancellationToken);
        return conversation is null ? null : new ConversationResponse(conversation.Id,
            conversation.Entries.OrderBy(entry => entry.Position).Select(ToResponse).ToArray());
    }

    private static ConversationEntryResponse ToResponse(ConversationEntry entry) =>
        new(entry.Position, entry.Question, entry.Answer, entry.NeedsClarification, entry.Result.CreatedAt,
            entry.ResultId, entry.ExecutedSql, entry.Result.ResultCharts.OrderBy(chart => chart.Position)
                .Select(chart => new ConversationChartResponse(chart.Id, ChartSpecReader.Read(chart.ChartSpec)))
                .ToArray(), entry.Result.SuggestedReportTitle);
}
