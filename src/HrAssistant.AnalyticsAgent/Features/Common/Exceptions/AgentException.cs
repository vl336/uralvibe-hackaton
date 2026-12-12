
namespace HrAssistant.Features.Common.Exceptions;

public sealed class AgentException(
    string message,
    int statusCode = 503,
    Exception? innerException = null) : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}
