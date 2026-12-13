namespace HrAssistant.Features.Reports.Exceptions;

public sealed class ReportNotFoundException(string reportId)
    : Exception($"Отчёт {reportId} не найден.");

public sealed class ReportAccessDeniedException(string reportId, string? message = null)
    : Exception(message ?? $"Доступ к отчёту {reportId} запрещён.");

public sealed class ReportConcurrencyException(string reportId)
    : Exception($"Отчёт {reportId} был изменён другим запросом. Обновите данные и повторите попытку.");

public sealed class ReportRefreshFailedException(string message)
    : Exception(message);

public sealed class ReportDataUnavailableException()
    : Exception("У результата нет сохранённых данных для отчёта. Повторите аналитический запрос.");
