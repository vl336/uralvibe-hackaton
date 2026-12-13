using System.Runtime.CompilerServices;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Validation;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Common.Telemetry;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class AgentCore(
    ILlmClient llmClient,
    IAnalyticsAccessProvider accessProvider,
    ToolRegistry toolRegistry,
    ToolRunner toolRunner,
    AgentTraceFactory traces,
    TimeProvider clock,
    IOptions<AiAgentConfig> configOptions) : IAiAgent
{
    private readonly AiAgentConfig config = configOptions.Value;

    public async Task<AiAgentResult> AskAsync(
        string question,
        IReadOnlyList<ConversationTurn> history,
        CancellationToken cancellationToken)
    {
        await foreach (var update in StreamAsync(question, history, cancellationToken))
        {
            if (update is AgentStreamCompleted completed)
            {
                return completed.Result;
            }
        }

        throw new AgentException("Поток агента завершился без результата.", 502);
    }

    public IAsyncEnumerable<AgentStreamEvent> StreamAsync(
        string question,
        IReadOnlyList<ConversationTurn> history,
        CancellationToken cancellationToken) =>
        StreamAsync(question, history, allowMetricQueries: true, cancellationToken);

    public async IAsyncEnumerable<AgentStreamEvent> StreamAsync(
        string question,
        IReadOnlyList<ConversationTurn> history,
        bool allowMetricQueries,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(config.MaxAgentDurationSeconds));
        var access = await accessProvider.GetAsync(timeout.Token);
        if (!access.IsAllowed)
        {
            throw new AgentException("Нет доступа к данным аналитики.", 403);
        }

        AnalyticsPlanValidator.CheckQuestionAccess(access, question);
        using var trace = traces.StartAgent(question.Trim(), cancellationToken);
        var traceContext = trace?.Context ?? default;

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var context = new ToolExecutionContext(access, allowMetricQueries)
        {
            Period = AnalyticsPeriod.Resolve(question, history, today)
        };
        var conversation = new AgentConversation(question, history, today, context.Period);
        var dataSets = new List<QueryDataSet>();
        var toolCallCount = 0;

        for (var round = 0; round <= config.MaxToolRounds; round++)
        {
            var tools = toolRegistry.GetDefinitions(context, includeCatalogDetails: round > 0);
            LlmTurn? turn = null;
            await foreach (var update in llmClient.StreamAsync(conversation.GetMessages(), tools, traceContext, timeout.Token))
            {
                switch (update)
                {
                    case LlmTextDelta delta:
                        yield return new AgentTextDelta(delta.Text, round);
                        break;
                    case LlmTurn completed:
                        turn = completed;
                        break;
                }
            }

            if (turn is null)
            {
                throw new AgentException("Поток модели завершился без результата.", 502);
            }

            if (turn.ToolMessage is not { } toolMessage)
            {
                trace?.Complete(turn.Text.Trim());
                yield return Complete(turn.Text.Trim(), false, dataSets, context);
                yield break;
            }

            toolCallCount += toolMessage.ToolCalls.Count;
            CheckToolLimits(round, toolCallCount);
            conversation.BeginToolRound(toolMessage);

            foreach (var call in toolMessage.ToolCalls)
            {
                timeout.Token.ThrowIfCancellationRequested();
                yield return new AgentToolStarted(call.Id, call.FunctionName);
                var result = await toolRunner.RunAsync(call, context, traceContext, timeout.Token);
                yield return new AgentToolCompleted(call.Id, call.FunctionName, result.Succeeded);

                if (result.Clarification is { } clarification)
                {
                    trace?.SetTag("langfuse.observation.metadata.needs_clarification", true);
                    trace?.Complete(clarification.Question);
                    yield return Complete(clarification.Question, true, dataSets, context, clarification.Options);
                    yield break;
                }

                conversation.AddToolResult(result);
                if (result.DataSet is { } dataSet)
                {
                    dataSets.Add(dataSet with { Name = $"Результат {dataSets.Count + 1}" });
                    if (dataSets.Count == 1 && toolMessage.ToolCalls.Count == 1 && result.DirectAnswer is { } answer)
                    {
                        trace?.Complete(answer);
                        yield return new AgentTextDelta(answer, round);
                        yield return Complete(answer, false, dataSets, context);
                        yield break;
                    }
                }
            }
        }

        throw new AgentException("Агент не завершил анализ в пределах заданных ограничений.", 502);
    }

    private void CheckToolLimits(int round, int callCount)
    {
        if (round == config.MaxToolRounds)
        {
            throw new AgentException("Агент превысил максимальное число циклов вызова инструментов.", 502);
        }

        if (callCount > config.MaxToolCalls)
        {
            throw new AgentException("Агент превысил максимальное число вызовов инструментов.", 502);
        }
    }

    private AgentStreamCompleted Complete(
        string answer,
        bool needsClarification,
        List<QueryDataSet> dataSets,
        ToolExecutionContext context,
        IReadOnlyList<string>? clarificationOptions = null) =>
        new(new AiAgentResult(answer, needsClarification, llmClient.Model, dataSets)
        {
            ExecutedSql = context.ExecutedSql.ToArray(),
            ClarificationOptions = clarificationOptions ?? []
        });
}
