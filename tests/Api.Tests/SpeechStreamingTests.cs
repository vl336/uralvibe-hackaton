using System.Net.WebSockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.Exceptions;
using HrAssistant.Features.Speech.Models;
using HrAssistant.Features.Speech.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Api.Tests;

public sealed class SpeechStreamingTests
{
    [Fact]
    public async Task HandleAsync_StreamsAudioAndForwardsPartialAndFinalEvents()
    {
        var session = new FakeSpeechStreamingSession();
        var client = new FakeSpeechStreamingClient(session);
        var handler = new SpeechWebSocketHandler(
            client,
            Options.Create(new SpeechConfig { MaxStreamSeconds = 30 }),
            NullLogger<SpeechWebSocketHandler>.Instance);

        var socket = new FakeWebSocket();
        socket.EnqueueIncomingBinary([1, 2, 3, 4]);
        socket.EnqueueIncomingText("""{"type":"end"}""");

        await handler.HandleAsync(socket, CancellationToken.None);

        Assert.Single(session.SentChunks);
        Assert.Equal([1, 2, 3, 4], session.SentChunks[0]);
        Assert.True(session.Completed);
        Assert.True(session.Disposed);

        var events = socket.SentTextMessages
            .Select(json => JsonSerializer.Deserialize<SpeechStreamEvent>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
            .ToList();

        Assert.Collection(
            events,
            ev =>
            {
                Assert.Equal("partial", ev.Type);
                Assert.Equal("привет", ev.Text);
            },
            ev =>
            {
                Assert.Equal("final", ev.Type);
                Assert.Equal("Привет, мир!", ev.Text);
                Assert.Equal(1, ev.Index);
            });
    }

    [Fact]
    public async Task HandleAsync_SendsErrorEventWhenSessionFails()
    {
        var client = new FailingSpeechStreamingClient(
            new SpeechRecognitionException(StatusCodes.Status503ServiceUnavailable, "Сервис распознавания речи не настроен."));
        var handler = new SpeechWebSocketHandler(
            client,
            Options.Create(new SpeechConfig { MaxStreamSeconds = 30 }),
            NullLogger<SpeechWebSocketHandler>.Instance);

        var socket = new FakeWebSocket();
        await handler.HandleAsync(socket, CancellationToken.None);

        Assert.Single(socket.SentTextMessages);
        var errorEvent = JsonSerializer.Deserialize<SpeechStreamEvent>(
            socket.SentTextMessages[0],
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(errorEvent);
        Assert.Equal("error", errorEvent.Type);
        Assert.Equal("Сервис распознавания речи не настроен.", errorEvent.Message);
    }

    private sealed class FailingSpeechStreamingClient(Exception exception) : ISpeechStreamingClient
    {
        public Task<ISpeechStreamingSession> StartSessionAsync(CancellationToken cancellationToken) =>
            Task.FromException<ISpeechStreamingSession>(exception);
    }

    private sealed class FakeSpeechStreamingClient(ISpeechStreamingSession session) : ISpeechStreamingClient
    {
        public Task<ISpeechStreamingSession> StartSessionAsync(CancellationToken cancellationToken) =>
            Task.FromResult(session);
    }

    private sealed class FakeSpeechStreamingSession : ISpeechStreamingSession
    {
        private readonly Channel<SpeechStreamEvent> _events = Channel.CreateUnbounded<SpeechStreamEvent>();

        public List<byte[]> SentChunks { get; } = [];
        public bool Completed { get; private set; }
        public bool Disposed { get; private set; }

        public Task SendAudioAsync(ReadOnlyMemory<byte> pcmChunk, CancellationToken cancellationToken)
        {
            SentChunks.Add(pcmChunk.ToArray());
            _events.Writer.TryWrite(new SpeechStreamEvent("partial", "привет", 0));
            return Task.CompletedTask;
        }

        public Task CompleteAudioAsync(CancellationToken cancellationToken)
        {
            Completed = true;
            _events.Writer.TryWrite(new SpeechStreamEvent("final", "Привет, мир!", 1));
            _events.Writer.TryComplete();
            return Task.CompletedTask;
        }

        public async IAsyncEnumerable<SpeechStreamEvent> ReadEventsAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var item in _events.Reader.ReadAllAsync(cancellationToken))
            {
                yield return item;
            }
        }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeWebSocket : WebSocket
    {
        private readonly Queue<(WebSocketMessageType Type, byte[] Payload)> _incoming = new();
        private WebSocketState _state = WebSocketState.Open;

        public List<string> SentTextMessages { get; } = [];

        public void EnqueueIncomingBinary(byte[] payload) =>
            _incoming.Enqueue((WebSocketMessageType.Binary, payload));

        public void EnqueueIncomingText(string text) =>
            _incoming.Enqueue((WebSocketMessageType.Text, Encoding.UTF8.GetBytes(text)));

        public override WebSocketCloseStatus? CloseStatus => null;
        public override string? CloseStatusDescription => null;
        public override WebSocketState State => _state;
        public override string? SubProtocol => null;

        public override void Abort() => _state = WebSocketState.Aborted;

        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
        {
            _state = WebSocketState.Closed;
            return Task.CompletedTask;
        }

        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
        {
            _state = WebSocketState.CloseSent;
            return Task.CompletedTask;
        }

        public override void Dispose() => _state = WebSocketState.Closed;

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
        {
            if (_incoming.Count == 0)
            {
                _state = WebSocketState.CloseReceived;
                return Task.FromResult(new WebSocketReceiveResult(0, WebSocketMessageType.Close, endOfMessage: true));
            }

            var (type, payload) = _incoming.Dequeue();
            payload.CopyTo(buffer.Array!, buffer.Offset);
            return Task.FromResult(new WebSocketReceiveResult(payload.Length, type, endOfMessage: true));
        }

        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
        {
            if (messageType == WebSocketMessageType.Text)
            {
                SentTextMessages.Add(Encoding.UTF8.GetString(buffer.Array!, buffer.Offset, buffer.Count));
            }

            return Task.CompletedTask;
        }
    }
}
