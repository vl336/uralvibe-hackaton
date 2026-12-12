using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using HrAssistant.Features.AnalyticsAgent.DTOs.Responses;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Features.AnalyticsAgent.Streaming;

internal sealed class AgentSseStream(ILogger<AgentSseStream> logger)
{
    public async IAsyncEnumerable<SseItem<object>> ReadAsync(
        IAsyncEnumerable<AgentStreamEvent> updates,
        Func<AiAgentResult, CancellationToken, Task<CompletedResponse>> save,
        Func<string, string?, CancellationToken, Task> fail,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = updates.GetAsyncEnumerator(cancellationToken);
        var terminal = false;
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (await ReadNextAsync(stream, save, fail, cancellationToken) is not { } item)
                {
                    yield break;
                }

                terminal = item.EventType is "completed" or "error";
                yield return item;
                if (terminal)
                {
                    yield break;
                }
            }
        }
        finally
        {
            if (!terminal)
            {
                await RecordTerminationAsync(fail, "cancelled", null);
            }
        }
    }

    private async ValueTask<SseItem<object>?> ReadNextAsync(
        IAsyncEnumerator<AgentStreamEvent> stream,
        Func<AiAgentResult, CancellationToken, Task<CompletedResponse>> save,
        Func<string, string?, CancellationToken, Task> fail,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!await stream.MoveNextAsync())
            {
                return await FailedAsync(StatusCodes.Status502BadGateway, "Поток агента завершился без результата.");
            }

            return stream.Current is AgentStreamCompleted completed
                ? new SseItem<object>(await save(completed.Result, cancellationToken), "completed")
                : FormatEvent(stream.Current);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (OperationCanceledException)
        {
            return await FailedAsync(StatusCodes.Status504GatewayTimeout, "Истекло время выполнения запроса аналитики.");
        }
        catch (AgentException exception)
        {
            return await FailedAsync(exception.StatusCode, exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Сбой при потоковом ответе аналитического агента.");
            return await FailedAsync(StatusCodes.Status500InternalServerError, "Не удалось выполнить запрос аналитики.");
        }

        async Task<SseItem<object>> FailedAsync(int statusCode, string message)
        {
            await RecordTerminationAsync(fail, "failed", message);
            return Error(statusCode, message);
        }
    }

    private async Task RecordTerminationAsync(
        Func<string, string?, CancellationToken, Task> fail, string status, string? message)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            await fail(status, message, timeout.Token);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Не удалось сохранить статус запуска аналитики.");
        }
    }

    private static SseItem<object> FormatEvent(AgentStreamEvent update) => update switch
    {
        AgentTextDelta delta => new(new { text = delta.Text, round = delta.Round }, "text_delta"),
        AgentToolStarted tool => new(new { id = tool.Id, name = tool.Name }, "tool_started"),
        AgentToolCompleted tool => new(new { id = tool.Id, name = tool.Name, succeeded = tool.Succeeded }, "tool_completed"),
        _ => throw new InvalidOperationException("Неизвестное событие аналитического агента.")
    };

    private static SseItem<object> Error(int statusCode, string message) =>
        new(new { statusCode, message }, "error");
}
