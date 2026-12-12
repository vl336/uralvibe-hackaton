using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Reports.DTOs.Responses;

namespace HrAssistant.Features.Reports.Helpers;

internal static class PanelMapper
{
    public static PanelResponse ToResponse(ReportPanel panel) =>
        new(panel.Id, panel.Position, ReadSpec(panel.ChartSpec));

    public static ChartSpec ReadSpec(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ChartSpec>(json, JsonSerializerOptions.Web)
                ?? throw new JsonException("Пустое описание графика.");
        }
        catch (JsonException exception)
        {
            throw new AgentException("Не удалось прочитать сохранённую конфигурацию графика.", 409, exception);
        }
    }
}
