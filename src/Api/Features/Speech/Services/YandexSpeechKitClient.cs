using System.Net.Http.Headers;
using System.Text.Json;
using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.Exceptions;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.Speech.Services;

public sealed class YandexSpeechKitClient(
    HttpClient httpClient,
    IOptions<SpeechConfig> options,
    ILogger<YandexSpeechKitClient> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<string> RecognizeAsync(ReadOnlyMemory<byte> pcmAudio, CancellationToken cancellationToken)
    {
        var config = options.Value;
        var (authScheme, authToken) = ResolveCredentials(config);

        var query = new List<string>
        {
            $"lang={Uri.EscapeDataString(config.Language)}",
            "format=lpcm",
            $"sampleRateHertz={config.SampleRateHertz}"
        };

        if (!string.IsNullOrWhiteSpace(config.FolderId))
        {
            query.Add($"folderId={Uri.EscapeDataString(config.FolderId)}");
        }

        var separator = config.Endpoint.Contains('?') ? '&' : '?';
        var requestUri = $"{config.Endpoint}{separator}{string.Join('&', query)}";

        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = new ReadOnlyMemoryContent(pcmAudio)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(authScheme, authToken);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, config.TimeoutSeconds)));

        HttpResponseMessage response;
        string payload;
        try
        {
            response = await httpClient.SendAsync(request, timeoutCts.Token);
            payload = await response.Content.ReadAsStringAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Превышено время ожидания ответа от Yandex SpeechKit.");
            throw new SpeechRecognitionException(StatusCodes.Status504GatewayTimeout, "Превышено время ожидания распознавания речи.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Ошибка сети при обращении к Yandex SpeechKit.");
            throw new SpeechRecognitionException(StatusCodes.Status502BadGateway, "Не удалось связаться с сервисом распознавания речи.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Yandex SpeechKit вернул статус {StatusCode}: {Body}", (int)response.StatusCode, payload);
                throw new SpeechRecognitionException(StatusCodes.Status502BadGateway, "Сервис распознавания речи вернул ошибку.");
            }

            try
            {
                var parsed = JsonSerializer.Deserialize<SpeechKitResponse>(payload, JsonOptions);
                return parsed?.Result?.Trim() ?? string.Empty;
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Некорректный JSON в ответе Yandex SpeechKit.");
                throw new SpeechRecognitionException(StatusCodes.Status502BadGateway, "Сервис распознавания речи вернул некорректный ответ.", ex);
            }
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

    private sealed record SpeechKitResponse(string? Result);
}
