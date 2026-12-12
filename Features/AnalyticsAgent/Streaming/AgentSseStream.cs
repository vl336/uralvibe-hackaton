using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Features.AnalyticsAgent.Streaming;

public sealed class AgentSseStream(ILogger<AgentSseStream> logger)
{
    public async IAsyncEnumerable<SseItem<object>> ReadAsync(
        IAsyncEnumerable<AgentStreamEvent> updates,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = updates.GetAsyncEnumerator(cancellationToken);
        while (!cancellationToken.IsCancellationRequested)
        {
            if (await ReadNextAsync(stream, cancellationToken) is not { } item)
            {
                yield break;
            }

            yield return item;
            if (item.EventType is "completed" or "error")
            {
                yield break;
            }
        }
    }

    private async ValueTask<SseItem<object>?> ReadNextAsync(
        IAsyncEnumerator<AgentStreamEvent> stream,
        CancellationToken cancellationToken)
    {
        try
        {
            return await stream.MoveNextAsync()
                ? FormatEvent(stream.Current)
                : Error(StatusCodes.Status502BadGateway, "Поток агента завершился без результата.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (OperationCanceledException)
        {
            return Error(StatusCodes.Status504GatewayTimeout, "Истекло время выполнения запроса аналитики.");
        }
        catch (AgentException exception)
        {
            return Error(exception.StatusCode, exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Сбой при потоковом ответе аналитического агента.");
            return Error(StatusCodes.Status500InternalServerError, "Не удалось выполнить запрос аналитики.");
        }
    }

    private static SseItem<object> FormatEvent(AgentStreamEvent update) => update switch
    {
        AgentTextDelta delta => new(new { text = delta.Text, round = delta.Round }, "text_delta"),
        AgentToolStarted tool => new(new { id = tool.Id, name = tool.Name }, "tool_started"),
        AgentToolCompleted tool => new(new { id = tool.Id, name = tool.Name, succeeded = tool.Succeeded }, "tool_completed"),
        AgentStreamCompleted completed => new(new
        {
            answer = ChartAnswerFormatter.EmbedData(completed.Result.Answer, completed.Result.DataSets),
            needsClarification = completed.Result.NeedsClarification,
            executedSql = completed.Result.ExecutedSql
        }, "completed"),
        _ => throw new InvalidOperationException("Неизвестное событие аналитического агента.")
    };

    private static SseItem<object> Error(int statusCode, string message) =>
        new(new { statusCode, message }, "error");
}
