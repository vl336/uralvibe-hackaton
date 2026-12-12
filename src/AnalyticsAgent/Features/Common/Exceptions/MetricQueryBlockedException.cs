namespace HrAssistant.Features.Common.Exceptions;

internal sealed class MetricQueryBlockedException()
    : Exception("Попытка расчёта показателя остановлена до выполнения запроса.");
