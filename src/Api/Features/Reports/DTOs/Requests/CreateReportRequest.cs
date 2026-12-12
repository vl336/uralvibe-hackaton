using System.ComponentModel.DataAnnotations;

namespace HrAssistant.Features.Reports.DTOs.Requests;

/// <summary>Название нового отчёта.</summary>
public sealed record CreateReportRequest([Required(ErrorMessage = "Укажите название отчёта.")] string Title);
