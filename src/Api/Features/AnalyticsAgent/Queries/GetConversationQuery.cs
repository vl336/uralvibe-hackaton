using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Entities;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.AnalyticsAgent.Repositories;
using MediatR;

namespace HrAssistant.Features.AnalyticsAgent.Queries;

internal sealed record GetConversationQuery(Guid ConversationId, int? BeforePosition, int Limit)
    : IRequest<ConversationResponse?>;

internal sealed class GetConversationHandler(ConversationRepository conversations, ICurrentUserContext user)
    : IRequestHandler<GetConversationQuery, ConversationResponse?>
{
    public async Task<ConversationResponse?> Handle(GetConversationQuery request, CancellationToken cancellationToken)
    {
        var conversation = await conversations.GetAsync(
            request.ConversationId, request.BeforePosition, request.Limit, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        var reportIds = await conversations.GetReportIdsByResultIdsAsync(
            conversation.Entries.Select(entry => entry.ResultId), cancellationToken);

        return new ConversationResponse(conversation.Id,
            conversation.Entries.OrderBy(entry => entry.Position)
                .Select(entry => ToResponse(entry, reportIds.GetValueOrDefault(entry.ResultId)))
                .ToArray(), conversation.Title);
    }

    private ConversationEntryResponse ToResponse(ConversationEntry entry, string? reportId) =>
        new(entry.Position, entry.Question, entry.Answer, entry.NeedsClarification, entry.Result.CreatedAt,
            entry.ResultId, user.CanViewSql ? entry.ExecutedSql : [], entry.Result.ResultCharts.OrderBy(chart => chart.Position)
                .Select(chart => new ConversationChartResponse(chart.Id, ChartSpecReader.Read(chart.ChartSpec)))
                .ToArray(), entry.Result.SuggestedReportTitle, reportId,
            entry.NeedsClarification && entry.ClarificationOptions.Length > 0 ? entry.ClarificationOptions : null);
}
