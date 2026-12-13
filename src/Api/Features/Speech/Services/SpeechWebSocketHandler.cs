using System.Net.WebSockets;
using System.Text.Json;
using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.Exceptions;
using HrAssistant.Features.Speech.Models;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.Speech.Services;

public sealed class SpeechWebSocketHandler(
    ISpeechStreamingClient streamingClient,
    IOptions<SpeechConfig> options,
    ILogger<SpeechWebSocketHandler> logger)
{
    private const int ReceiveBufferSize = 16 * 1024;
    private const int MaxFrameBytes = 256 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task HandleAsync(WebSocket webSocket, CancellationToken cancellationToken)
    {
        var maxStreamSeconds = Math.Max(5, options.Value.MaxStreamSeconds);
        using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        sessionCts.CancelAfter(TimeSpan.FromSeconds(maxStreamSeconds));

        ISpeechStreamingSession? session = null;
        try
        {
            session = await streamingClient.StartSessionAsync(sessionCts.Token);

            var receiveTask = RunReceiveClientAudioAsync(webSocket, session, sessionCts);
            var forwardTask = RunForwardSpeechEventsAsync(webSocket, session, sessionCts);

            await Task.WhenAll(receiveTask, forwardTask);
            await CloseGracefullyAsync(webSocket, WebSocketCloseStatus.NormalClosure, "Распознавание завершено.");
        }
        catch (SpeechRecognitionException ex)
        {
            await SendEventSafeAsync(
                webSocket,
                new SpeechStreamEvent("error", Message: ex.Message),
                CancellationToken.None);
            await CloseGracefullyAsync(webSocket, WebSocketCloseStatus.InternalServerError, ex.Message);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await CloseGracefullyAsync(webSocket, WebSocketCloseStatus.NormalClosure, "Соединение закрыто.");
        }
        catch (OperationCanceledException)
        {
            await SendEventSafeAsync(
                webSocket,
                new SpeechStreamEvent("error", Message: "Превышена максимальная длительность голосовой сессии."),
                CancellationToken.None);
            await CloseGracefullyAsync(webSocket, WebSocketCloseStatus.NormalClosure, "Превышена длительность сессии.");
        }
        catch (WebSocketException ex)
        {
            logger.LogDebug(ex, "WebSocket-соединение распознавания речи прервано клиентом.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Непредвиденная ошибка в потоковом распознавании речи.");
            await SendEventSafeAsync(
                webSocket,
                new SpeechStreamEvent("error", Message: "Внутренняя ошибка сервиса распознавания речи."),
                CancellationToken.None);
            await CloseGracefullyAsync(webSocket, WebSocketCloseStatus.InternalServerError, "Внутренняя ошибка.");
        }
        finally
        {
            if (session is not null)
            {
                await session.DisposeAsync();
            }
        }
    }

    private async Task RunReceiveClientAudioAsync(
        WebSocket webSocket,
        ISpeechStreamingSession session,
        CancellationTokenSource sessionCts)
    {
        try
        {
            await ReceiveClientAudioAsync(webSocket, session, sessionCts);
        }
        catch
        {
            await sessionCts.CancelAsync();
            throw;
        }
    }

    private static async Task RunForwardSpeechEventsAsync(
        WebSocket webSocket,
        ISpeechStreamingSession session,
        CancellationTokenSource sessionCts)
    {
        try
        {
            await ForwardSpeechEventsAsync(webSocket, session, sessionCts.Token);
        }
        finally
        {
            await sessionCts.CancelAsync();
        }
    }

    private async Task ReceiveClientAudioAsync(
        WebSocket webSocket,
        ISpeechStreamingSession session,
        CancellationTokenSource sessionCts)
    {
        var buffer = new byte[ReceiveBufferSize];
        using var messageBuffer = new MemoryStream();

        while (webSocket.State == WebSocketState.Open && !sessionCts.IsCancellationRequested)
        {
            var result = await webSocket.ReceiveAsync(buffer, sessionCts.Token);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                await session.CompleteAudioAsync(CancellationToken.None);
                break;
            }

            if (result.Count > 0)
            {
                if (messageBuffer.Length + result.Count > MaxFrameBytes)
                {
                    throw new SpeechRecognitionException(
                        StatusCodes.Status400BadRequest,
                        "Размер аудиофрейма превышает допустимый предел.");
                }

                messageBuffer.Write(buffer, 0, result.Count);
            }

            if (!result.EndOfMessage)
            {
                continue;
            }

            var payload = messageBuffer.GetBuffer().AsMemory(0, (int)messageBuffer.Length);

            if (result.MessageType == WebSocketMessageType.Binary)
            {
                await session.SendAudioAsync(payload, sessionCts.Token);
            }
            else if (result.MessageType == WebSocketMessageType.Text)
            {
                if (IsEndControlMessage(payload.Span))
                {
                    await session.CompleteAudioAsync(sessionCts.Token);
                    break;
                }
            }

            messageBuffer.SetLength(0);
        }
    }

    private static async Task ForwardSpeechEventsAsync(
        WebSocket webSocket,
        ISpeechStreamingSession session,
        CancellationToken cancellationToken)
    {
        await foreach (var speechEvent in session.ReadEventsAsync(cancellationToken))
        {
            if (webSocket.State != WebSocketState.Open)
            {
                break;
            }

            await SendEventAsync(webSocket, speechEvent, cancellationToken);
        }
    }

    private static bool IsEndControlMessage(ReadOnlySpan<byte> utf8Payload)
    {
        if (utf8Payload.IsEmpty)
        {
            return false;
        }

        try
        {
            var control = JsonSerializer.Deserialize<ClientControlMessage>(utf8Payload, JsonOptions);
            return string.Equals(control?.Type, "end", StringComparison.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static async Task SendEventAsync(
        WebSocket webSocket,
        SpeechStreamEvent speechEvent,
        CancellationToken cancellationToken)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(speechEvent, JsonOptions);
        await webSocket.SendAsync(json, WebSocketMessageType.Text, endOfMessage: true, cancellationToken);
    }

    private static async Task SendEventSafeAsync(
        WebSocket webSocket,
        SpeechStreamEvent speechEvent,
        CancellationToken cancellationToken)
    {
        if (webSocket.State != WebSocketState.Open)
        {
            return;
        }

        try
        {
            await SendEventAsync(webSocket, speechEvent, cancellationToken);
        }
        catch
        {
            // Игнорируем ошибки отправки при закрытии соединения.
        }
    }

    private static async Task CloseGracefullyAsync(
        WebSocket webSocket,
        WebSocketCloseStatus status,
        string description)
    {
        if (webSocket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            try
            {
                await webSocket.CloseAsync(status, description, CancellationToken.None);
            }
            catch
            {
                // Соединение уже закрыто.
            }
        }
    }

    private sealed record ClientControlMessage(string? Type);
}
