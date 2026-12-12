using HrAssistant.Api.Features.Common.Helpers;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Reports.DTOs.Responses;

namespace HrAssistant.Features.Reports.Helpers;

internal static class PanelMapper
{
    public static PanelResponse ToResponse(ReportPanel panel) =>
        new(panel.Id, panel.Position, ChartSpecReader.Read(panel.ChartSpec));
}
