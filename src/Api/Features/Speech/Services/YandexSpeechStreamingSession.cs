using System.Runtime.CompilerServices;
using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using HrAssistant.Features.Speech.Exceptions;
using HrAssistant.Features.Speech.Models;
using Speechkit.Stt.V3;
using GrpcStatusCode = Grpc.Core.StatusCode;

namespace HrAssistant.Features.Speech.Services;

internal sealed class YandexSpeechStreamingSession(
    GrpcChannel channel,
    AsyncDuplexStreamingCall<StreamingRequest, StreamingResponse> call,
    ILogger logger) : ISpeechStreamingSession
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private bool _completed;
    private int _disposed;

    public async Task SendAudioAsync(ReadOnlyMemory<byte> pcmChunk, CancellationToken cancellationToken)
    {
        if (pcmChunk.IsEmpty || Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        try
        {
            await _writeLock.WaitAsync(cancellationToken);
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (_completed || Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            await call.RequestStream.WriteAsync(new StreamingRequest
            {
                Chunk = new AudioChunk
                {
                    Data = ByteString.CopyFrom(pcmChunk.Span)
                }
            }, cancellationToken);
        }
        catch (RpcException ex) when (cancellationToken.IsCancellationRequested && ex.StatusCode == GrpcStatusCode.Cancelled)
        {
            throw new OperationCanceledException(cancellationToken);
        }
        catch (RpcException ex)
        {
            logger.LogWarning(ex, "Ошибка отправки аудиофрагмента в Yandex SpeechKit ({StatusCode}).", ex.StatusCode);
            throw YandexSpeechStreamingClient.MapRpcException(ex);
        }
        finally
        {
            try
            {
                _writeLock.Release();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    public async Task CompleteAudioAsync(CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        try
        {
            await _writeLock.WaitAsync(cancellationToken);
        }
        catch (ObjectDisposedException)
        {
            return;
        }

        try
        {
            if (_completed || Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            _completed = true;
            await call.RequestStream.CompleteAsync();
        }
        catch (RpcException ex) when (ex.StatusCode == GrpcStatusCode.Cancelled)
        {
            // Стрим уже закрыт сервером или отменён.
        }
        finally
        {
            try
            {
                _writeLock.Release();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    public async IAsyncEnumerable<SpeechStreamEvent> ReadEventsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var enumerator = call.ResponseStream.ReadAllAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
        while (true)
        {
            bool hasNext;
            try
            {
                hasNext = await enumerator.MoveNextAsync();
            }
            catch (RpcException ex) when (cancellationToken.IsCancellationRequested && ex.StatusCode == GrpcStatusCode.Cancelled)
            {
                yield break;
            }
            catch (RpcException ex)
            {
                logger.LogWarning(ex, "Ошибка чтения потока распознавания Yandex SpeechKit ({StatusCode}).", ex.StatusCode);
                throw YandexSpeechStreamingClient.MapRpcException(ex);
            }

            if (!hasNext)
            {
                yield break;
            }

            var mapped = MapResponse(enumerator.Current);
            if (mapped is not null)
            {
                yield return mapped;
            }
        }
    }

    private static SpeechStreamEvent? MapResponse(StreamingResponse response)
    {
        switch (response.EventCase)
        {
            case StreamingResponse.EventOneofCase.Partial:
            {
                var text = response.Partial.Alternatives.FirstOrDefault()?.Text?.Trim();
                return string.IsNullOrEmpty(text)
                    ? null
                    : new SpeechStreamEvent("partial", text, response.AudioCursors?.FinalIndex);
            }
            case StreamingResponse.EventOneofCase.Final:
            {
                var text = response.Final.Alternatives.FirstOrDefault()?.Text?.Trim();
                return string.IsNullOrEmpty(text)
                    ? null
                    : new SpeechStreamEvent("final", text, response.AudioCursors?.FinalIndex ?? 0);
            }
            case StreamingResponse.EventOneofCase.FinalRefinement:
            {
                if (response.FinalRefinement.TypeCase != FinalRefinement.TypeOneofCase.NormalizedText)
                {
                    return null;
                }

                var text = response.FinalRefinement.NormalizedText.Alternatives.FirstOrDefault()?.Text?.Trim();
                return string.IsNullOrEmpty(text)
                    ? null
                    : new SpeechStreamEvent("final", text, response.FinalRefinement.FinalIndex);
            }
            default:
                return null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        call.Dispose();
        await channel.ShutdownAsync().ConfigureAwait(false);
        channel.Dispose();
        _writeLock.Dispose();
    }
}
