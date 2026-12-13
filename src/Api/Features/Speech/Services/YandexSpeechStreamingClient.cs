using Grpc.Core;
using Grpc.Net.Client;
using GrpcStatusCode = Grpc.Core.StatusCode;
using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.Exceptions;
using Microsoft.Extensions.Options;
using Speechkit.Stt.V3;

namespace HrAssistant.Features.Speech.Services;

public sealed class YandexSpeechStreamingClient(
    IOptions<SpeechConfig> options,
    ILogger<YandexSpeechStreamingClient> logger) : ISpeechStreamingClient
{
    public async Task<ISpeechStreamingSession> StartSessionAsync(CancellationToken cancellationToken)
    {
        var config = options.Value;
        var (authScheme, authToken) = ResolveCredentials(config);

        if (!Uri.TryCreate(config.StreamingEndpoint, UriKind.Absolute, out var endpointUri))
        {
            throw new SpeechRecognitionException(
                StatusCodes.Status503ServiceUnavailable,
                "Некорректный адрес потокового сервиса распознавания речи.");
        }

        var metadata = new Metadata
        {
            { "authorization", $"{authScheme} {authToken}" }
        };

        if (!string.IsNullOrWhiteSpace(config.FolderId))
        {
            metadata.Add("x-folder-id", config.FolderId.Trim());
        }

        var channel = GrpcChannel.ForAddress(endpointUri);
        AsyncDuplexStreamingCall<StreamingRequest, StreamingResponse>? call = null;

        try
        {
            var client = new Recognizer.RecognizerClient(channel);
            call = client.RecognizeStreaming(headers: metadata, cancellationToken: cancellationToken);

            var sessionOptions = new StreamingOptions
            {
                RecognitionModel = new RecognitionModelOptions
                {
                    Model = string.IsNullOrWhiteSpace(config.Model) ? "general" : config.Model.Trim(),
                    AudioFormat = new AudioFormatOptions
                    {
                        RawAudio = new RawAudio
                        {
                            AudioEncoding = RawAudio.Types.AudioEncoding.Linear16Pcm,
                            SampleRateHertz = config.SampleRateHertz,
                            AudioChannelCount = 1
                        }
                    },
                    TextNormalization = new TextNormalizationOptions
                    {
                        TextNormalization = TextNormalizationOptions.Types.TextNormalization.Enabled,
                        ProfanityFilter = false,
                        LiteratureText = false
                    },
                    LanguageRestriction = new LanguageRestrictionOptions
                    {
                        RestrictionType = LanguageRestrictionOptions.Types.LanguageRestrictionType.Whitelist,
                        LanguageCode = { config.Language }
                    },
                    AudioProcessingType = RecognitionModelOptions.Types.AudioProcessingType.RealTime
                }
            };

            await call.RequestStream.WriteAsync(new StreamingRequest
            {
                SessionOptions = sessionOptions
            }, cancellationToken);

            return new YandexSpeechStreamingSession(channel, call, logger);
        }
        catch (RpcException ex) when (cancellationToken.IsCancellationRequested && ex.StatusCode == GrpcStatusCode.Cancelled)
        {
            call?.Dispose();
            await channel.ShutdownAsync().ConfigureAwait(false);
            channel.Dispose();
            throw new OperationCanceledException(cancellationToken);
        }
        catch (RpcException ex)
        {
            call?.Dispose();
            await channel.ShutdownAsync().ConfigureAwait(false);
            channel.Dispose();
            logger.LogWarning(ex, "Ошибка запуска потокового распознавания Yandex SpeechKit ({StatusCode}).", ex.StatusCode);
            throw MapRpcException(ex);
        }
        catch
        {
            call?.Dispose();
            await channel.ShutdownAsync().ConfigureAwait(false);
            channel.Dispose();
            throw;
        }
    }

    private static (string Scheme, string Token) ResolveCredentials(SpeechConfig config)
    {
        if (!string.IsNullOrWhiteSpace(config.ApiKey))
        {
            return ("Api-Key", config.ApiKey.Trim());
        }

        if (!string.IsNullOrWhiteSpace(config.IamToken))
        {
            return ("Bearer", config.IamToken.Trim());
        }

        throw new SpeechRecognitionException(
            StatusCodes.Status503ServiceUnavailable,
            "Сервис распознавания речи не настроен.");
    }

    internal static SpeechRecognitionException MapRpcException(RpcException ex) =>
        ex.StatusCode switch
        {
            GrpcStatusCode.DeadlineExceeded => new SpeechRecognitionException(
                StatusCodes.Status504GatewayTimeout,
                "Превышено время ожидания распознавания речи.",
                ex),
            GrpcStatusCode.Unauthenticated or GrpcStatusCode.PermissionDenied => new SpeechRecognitionException(
                StatusCodes.Status503ServiceUnavailable,
                "Ошибка авторизации сервиса распознавания речи.",
                ex),
            _ => new SpeechRecognitionException(
                StatusCodes.Status502BadGateway,
                "Сервис распознавания речи вернул ошибку.",
                ex)
        };
}
