namespace HrAssistant.Features.Reports.Exceptions;

public sealed class ReportNotFoundException(string reportId)
    : Exception($"Отчёт {reportId} не найден.");

public sealed class ReportAccessDeniedException(string reportId)
    : Exception($"Доступ к отчёту {reportId} запрещён.");

public sealed class ReportConcurrencyException(string reportId)
    : Exception($"Отчёт {reportId} был изменён другим запросом. Обновите данные и повторите попытку.");

public sealed class ReportRefreshFailedException(string message)
    : Exception(message);
