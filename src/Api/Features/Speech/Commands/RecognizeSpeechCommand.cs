using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.Exceptions;
using HrAssistant.Features.Speech.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.Speech.Commands;

public sealed record RecognizeSpeechCommand(byte[] AudioBytes) : IRequest<string>;

public sealed class RecognizeSpeechCommandHandler(
    YandexSpeechKitClient client,
    IOptions<SpeechConfig> options) : IRequestHandler<RecognizeSpeechCommand, string>
{
    private const int WavHeaderLength = 44;

    public async Task<string> Handle(RecognizeSpeechCommand request, CancellationToken cancellationToken)
    {
        var maxBytes = options.Value.MaxAudioBytes;
        if (request.AudioBytes.Length == 0)
        {
            throw new SpeechRecognitionException(StatusCodes.Status400BadRequest, "Аудиофайл не должен быть пустым.");
        }

        if (request.AudioBytes.Length > maxBytes)
        {
            throw new SpeechRecognitionException(StatusCodes.Status400BadRequest, "Размер аудиофайла превышает допустимый предел.");
        }

        ReadOnlyMemory<byte> pcmAudio = StripWavHeaderIfPresent(request.AudioBytes);
        if (pcmAudio.IsEmpty)
        {
            throw new SpeechRecognitionException(StatusCodes.Status400BadRequest, "Аудиофайл не содержит звуковых данных.");
        }

        return await client.RecognizeAsync(pcmAudio, cancellationToken);
    }

    private static ReadOnlyMemory<byte> StripWavHeaderIfPresent(byte[] bytes)
    {
        if (bytes.Length >= WavHeaderLength
            && bytes[0] == (byte)'R' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F' && bytes[3] == (byte)'F'
            && bytes[8] == (byte)'W' && bytes[9] == (byte)'A' && bytes[10] == (byte)'V' && bytes[11] == (byte)'E')
        {
            return bytes.AsMemory(WavHeaderLength);
        }

        return bytes;
    }
}
