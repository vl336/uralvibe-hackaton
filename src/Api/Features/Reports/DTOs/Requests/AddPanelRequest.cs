using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace HrAssistant.Features.Reports.DTOs.Requests;

/// <summary>Ссылка на график из завершённого ответа агента.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AddPanelRequest(
    [Required(ErrorMessage = "Укажите идентификатор результата.")] string ResultId,
    [Required(ErrorMessage = "Укажите идентификатор графика.")] string ChartId);
