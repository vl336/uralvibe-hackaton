namespace HrAssistant.Features.Speech.Services;

public interface ISpeechStreamingClient
{
    Task<ISpeechStreamingSession> StartSessionAsync(CancellationToken cancellationToken);
}
