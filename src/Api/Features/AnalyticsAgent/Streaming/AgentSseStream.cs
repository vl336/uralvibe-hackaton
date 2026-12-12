using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Conversations.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Streaming;

internal sealed class AgentSseStream(
    ILogger<AgentSseStream> logger,
    AnalyticsResultService results,
    IConversationService conversationService)
{
    public async IAsyncEnumerable<SseItem<object>> ReadAsync(
        string conversationId,
        string runId,
        string ownerId,
        string question,
        IAsyncEnumerable<AgentStreamEvent> updates,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = updates.GetAsyncEnumerator(cancellationToken);
        while (!cancellationToken.IsCancellationRequested)
        {
            if (await ReadNextAsync(conversationId, runId, ownerId, question, stream, cancellationToken) is not { } item)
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
        string conversationId,
        string runId,
        string ownerId,
        string question,
        IAsyncEnumerator<AgentStreamEvent> stream,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!await stream.MoveNextAsync())
            {
                await conversationService.FailRunAsync(runId, "failed", "Поток агента завершился без результата.", CancellationToken.None);
                return Error(StatusCodes.Status502BadGateway, "Поток агента завершился без результата.");
            }

            return await FormatEventAsync(conversationId, runId, ownerId, question, stream.Current, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await conversationService.FailRunAsync(runId, "cancelled", null, CancellationToken.None);
            return null;
        }
        catch (OperationCanceledException)
        {
            await conversationService.FailRunAsync(runId, "failed", "Истекло время выполнения запроса аналитики.", CancellationToken.None);
            return Error(StatusCodes.Status504GatewayTimeout, "Истекло время выполнения запроса аналитики.");
        }
        catch (AgentException exception)
        {
            await conversationService.FailRunAsync(runId, "failed", exception.Message, CancellationToken.None);
            return Error(exception.StatusCode, exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Сбой при потоковом ответе аналитического агента.");
            await conversationService.FailRunAsync(runId, "failed", "Не удалось выполнить запрос аналитики.", CancellationToken.None);
            return Error(StatusCodes.Status500InternalServerError, "Не удалось выполнить запрос аналитики.");
        }
    }

    private async ValueTask<SseItem<object>> FormatEventAsync(
        string conversationId,
        string runId,
        string ownerId,
        string question,
        AgentStreamEvent update,
        CancellationToken cancellationToken) => update switch
    {
        AgentTextDelta delta => new(new { text = delta.Text, round = delta.Round }, "text_delta"),
        AgentToolStarted tool => new(new { id = tool.Id, name = tool.Name }, "tool_started"),
        AgentToolCompleted tool => new(new { id = tool.Id, name = tool.Name, succeeded = tool.Succeeded }, "tool_completed"),
        AgentStreamCompleted completed => new(
            await results.SaveAsync(conversationId, runId, ownerId, question, completed.Result, cancellationToken),
            "completed"),
        _ => throw new InvalidOperationException("Неизвестное событие аналитического агента.")
    };

    private static SseItem<object> Error(int statusCode, string message) =>
        new(new { statusCode, message }, "error");
}
