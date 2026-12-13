using HrAssistant.Features.Speech.Models;

namespace HrAssistant.Features.Speech.Services;

public interface ISpeechStreamingClient
{
    Task<ISpeechStreamingSession> StartSessionAsync(CancellationToken cancellationToken);
}

public interface ISpeechStreamingSession : IAsyncDisposable
{
    Task SendAudioAsync(ReadOnlyMemory<byte> pcmChunk, CancellationToken cancellationToken);
    Task CompleteAudioAsync(CancellationToken cancellationToken);
    IAsyncEnumerable<SpeechStreamEvent> ReadEventsAsync(CancellationToken cancellationToken);
}
