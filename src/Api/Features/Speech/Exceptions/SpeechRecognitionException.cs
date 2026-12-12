namespace HrAssistant.Features.Speech.Exceptions;

public sealed class SpeechRecognitionException(int statusCode, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public int StatusCode { get; } = statusCode;
}
