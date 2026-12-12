using System.Runtime.CompilerServices;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Constants;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Common.Telemetry;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class AgentCore(
    ILlmClient llmClient,
    ToolRegistry toolRegistry,
    ToolRunner toolRunner,
    AgentTraceFactory traces,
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

    public async IAsyncEnumerable<AgentStreamEvent> StreamAsync(
        string question,
        IReadOnlyList<ConversationTurn> history,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(config.MaxAgentDurationSeconds));
        using var trace = traces.StartAgent(question.Trim(), cancellationToken);
        var traceContext = trace?.Context ?? default;

        var context = new ToolExecutionContext();
        var messages = CreateMessages(question, history);
        var dataSets = new List<QueryDataSet>();
        var toolCallCount = 0;

        for (var round = 0; round <= config.MaxToolRounds; round++)
        {
            var tools = toolRegistry.GetDefinitions(!context.Schema.IsEmpty);
            LlmTurn? turn = null;
            await foreach (var update in llmClient.StreamAsync(messages, tools, traceContext, timeout.Token))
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
            messages.Add(toolMessage);

            foreach (var call in toolMessage.ToolCalls)
            {
                timeout.Token.ThrowIfCancellationRequested();
                yield return new AgentToolStarted(call.Id, call.FunctionName);
                var result = await toolRunner.RunAsync(call, context, traceContext, timeout.Token);
                yield return new AgentToolCompleted(call.Id, call.FunctionName, result.Succeeded);

                if (result.Clarification is { } clarification)
                {
                    trace?.SetTag("langfuse.observation.metadata.needs_clarification", true);
                    trace?.Complete(clarification);
                    yield return Complete(clarification, true, dataSets, context);
                    yield break;
                }

                messages.Add(result.Message);
                if (result.DataSet is { } dataSet)
                {
                    dataSets.Add(dataSet with { Name = $"Результат {dataSets.Count + 1}" });
                }
            }
        }

        throw new AgentException("Агент не завершил анализ в пределах заданных ограничений.", 502);
    }

    private static List<ChatMessage> CreateMessages(string question, IReadOnlyList<ConversationTurn> history)
    {
        var messages = new List<ChatMessage>
        {
            ChatMessage.CreateSystemMessage(Prompts.System + "\n\n" + AnswerFormat.Instructions)
        };
        foreach (var turn in history)
        {
            messages.Add(ChatMessage.CreateUserMessage(turn.Question));
            messages.Add(ChatMessage.CreateAssistantMessage(turn.Answer));
        }

        messages.Add(ChatMessage.CreateUserMessage(question.Trim()));
        return messages;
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
        ToolExecutionContext context) =>
        new(new AiAgentResult(answer, needsClarification, llmClient.Model, dataSets)
        {
            ExecutedSql = context.ExecutedSql.ToArray()
        });
}
