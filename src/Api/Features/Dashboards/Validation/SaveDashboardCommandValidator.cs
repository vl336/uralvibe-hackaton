using FluentValidation;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Api.Features.Common.Validation;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Dashboards.Commands;
using HrAssistant.Features.Dashboards.Models;

namespace HrAssistant.Features.Dashboards.Validation;

internal sealed class SaveDashboardCommandValidator : AbstractValidator<SaveDashboardCommand>
{
    public SaveDashboardCommandValidator()
    {
        RuleFor(command => command.Request.Title)
            .Must(title => title?.Trim().Length is > 0 and <= 120)
            .WithMessage("Введите название дашборда длиной до 120 символов.")
            .OverridePropertyName("title");
        RuleFor(command => command.Request.ConversationId)
            .NotEmpty().WithMessage("Выберите диалог.")
            .OverridePropertyName("conversationId");
        RuleFor(command => command.Request.Version)
            .NotNull().When(command => command.Id is not null)
            .WithMessage("При изменении дашборда укажите его версию.")
            .OverridePropertyName("version");
        RuleFor(command => command.Request.ReportId)
            .NotEmpty().When(command => command.Request.ReportVersion is not null || command.Request.ReportViewConfig is not null)
            .WithMessage("Укажите отчёт текущего диалога.")
            .OverridePropertyName("reportId");
        RuleFor(command => command.Request.ReportVersion)
            .NotNull().When(command => command.Request.ReportViewConfig is not null)
            .WithMessage("Укажите версию редактируемого отчёта.")
            .OverridePropertyName("reportVersion");
        RuleFor(command => command.Request.Widgets).Custom(ValidateWidgets);
    }

    public static void ValidateChartSources(
        IReadOnlyList<DashboardWidget> widgets, IReadOnlyDictionary<string, DashboardSource> sources)
    {
        if (widgets.Any(item => item.ChartView is not null
            && sources[item.SourceId] is not { Kind: "chart", ChartSpec: not null }))
        {
            throw new AgentException("Для таблиц и показателей нельзя выбрать тип графика.", StatusCodes.Status400BadRequest);
        }
    }

    private static void ValidateWidgets(IReadOnlyList<DashboardWidget> widgets, ValidationContext<SaveDashboardCommand> context)
    {
        if (widgets is not { Count: > 0 })
        {
            context.AddFailure("widgets", "Добавьте хотя бы один виджет.");
            return;
        }

        var ids = new HashSet<Guid>();
        var occupied = new Dictionary<int, int>();
        foreach (var item in widgets)
        {
            if (ValidateWidget(item, ids) is { } error)
            {
                context.AddFailure("widgets", error);
                return;
            }

            if (!TryPlace(item, occupied))
            {
                context.AddFailure("widgets", "Виджеты на дашборде не должны пересекаться.");
                return;
            }
        }
    }

    private static string? ValidateWidget(DashboardWidget? item, HashSet<Guid> ids)
    {
        if (item is null || item.Id == Guid.Empty || !ids.Add(item.Id))
        {
            return "Каждый виджет должен иметь уникальный идентификатор.";
        }

        if (string.IsNullOrWhiteSpace(item.SourceId) || item.SourceId.Length > 120)
        {
            return "Укажите источник для каждого виджета.";
        }

        if (item.Title?.Trim().Length is not (> 0 and <= 160))
        {
            return "Введите название виджета длиной до 160 символов.";
        }

        if (item.ChartView is not null && !ChartValidator.IsValidView(item.ChartView))
        {
            return "Укажите допустимый тип графика.";
        }

        if (item.W is < 2 or > 12 || item.H is < 1 or > 24 ||
            item.X < 0 || item.X > 12 - item.W || item.Y < 0 || item.Y > int.MaxValue - item.H)
        {
            return "Проверьте положение виджета, ширину от 2 до 12 колонок и высоту от 1 до 24 строк.";
        }

        return null;
    }

    private static bool TryPlace(DashboardWidget item, Dictionary<int, int> occupied)
    {
        // Один бит соответствует одной из 12 колонок сетки.
        var columns = ((1 << item.W) - 1) << item.X;
        for (var y = item.Y; y < item.Y + item.H; y++)
        {
            var row = occupied.GetValueOrDefault(y);
            if ((row & columns) != 0)
            {
                return false;
            }

            occupied[y] = row | columns;
        }

        return true;
    }
}
