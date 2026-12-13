using System.ComponentModel.DataAnnotations;

namespace HrAssistant.Features.Reports.DTOs.Requests;

public sealed class ListReportsRequest
{
    [RegularExpression("owned|shared|favorites", ErrorMessage = "Укажите owned, shared или favorites.")]
    public string Scope { get; init; } = "owned";

    [MaxLength(200)]
    public string? Query { get; init; }

    [MaxLength(160)]
    public string? Author { get; init; }

    [RegularExpression("all|table|chart", ErrorMessage = "Допустимые типы отчёта — all, table или chart.")]
    public string Type { get; init; } = "all";

    [RegularExpression("all|only", ErrorMessage = "Для избранного укажите all или only.")]
    public string Favorites { get; init; } = "all";

    [RegularExpression("all|7|30|90", ErrorMessage = "Период обновления — all, 7, 30 или 90 дней.")]
    public string Period { get; init; } = "all";

    [RegularExpression("newest|oldest|title|favorites", ErrorMessage = "Неизвестный порядок сортировки.")]
    public string Sort { get; init; } = "newest";

    [Range(0, int.MaxValue)]
    public int Offset { get; init; }

    [Range(1, 100)]
    public int Limit { get; init; } = 50;
}
