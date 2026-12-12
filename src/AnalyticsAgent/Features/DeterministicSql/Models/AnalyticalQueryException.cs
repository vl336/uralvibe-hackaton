namespace HrAssistant.Features.DeterministicSql.Models;

internal sealed class AnalyticalQueryException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
