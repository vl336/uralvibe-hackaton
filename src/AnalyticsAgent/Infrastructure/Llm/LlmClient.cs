using System.ClientModel.Primitives;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Common.Telemetry;
using OpenAI.Chat;

namespace HrAssistant.Infrastructure.Llm;

internal sealed class LlmClient(ChatClient? chatClient, string model, int maxOutputTokens,
    AgentTraceFactory traces, AnswerUsage meter) : ILlmClient
{
    public string Model { get; } = model;

    public async IAsyncEnumerable<LlmStreamUpdate> StreamAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ChatTool> tools,
        ActivityContext traceContext,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var trace = traces.StartGeneration(traceContext, cancellationToken);
        trace?.SetTag("gen_ai.request.model", Model);
        if (trace is { CapturePayloads: true })
        {
            trace.SetInput("[" + string.Join(",", messages.Select(SerializeMessage)) + "]");
        }

        if (chatClient is null)
        {
            throw new AgentException(
                "Не настроен ключ OpenAI. Укажите AnalyticsAgent:OpenAIApiKey.");
        }

        if (maxOutputTokens is < 100 or > 8_000)
        {
            throw new AgentException("MaxOutputTokens должен быть от 100 до 8000.");
        }

        var completionOptions = new ChatCompletionOptions
        {
            MaxOutputTokenCount = maxOutputTokens
        };
        foreach (var tool in tools)
        {
            completionOptions.Tools.Add(tool);
        }

        var text = new StringBuilder();
        var toolCalls = new SortedDictionary<int, LlmToolCallBuilder>();
        ChatFinishReason? finishReason = null;
        ChatTokenUsage? tokens = null;
        var updates = chatClient.CompleteChatStreamingAsync(messages, completionOptions, cancellationToken);
        await using var stream = updates.GetAsyncEnumerator(cancellationToken);
        while (await ReadNextAsync(stream, cancellationToken))
        {
            var update = stream.Current;
            finishReason = update.FinishReason ?? finishReason;
            if (update.Usage is { } current)
            {
                meter.RecordTokens(current, tokens);
                tokens = current;
                trace?.SetTag("gen_ai.usage.input_tokens", current.InputTokenCount);
                trace?.SetTag("gen_ai.usage.output_tokens", current.OutputTokenCount);
                trace?.SetTag("gen_ai.usage.cache_read.input_tokens", AnswerUsage.CachedTokens(current));
            }

            foreach (var toolCall in update.ToolCallUpdates)
            {
                if (!toolCalls.TryGetValue(toolCall.Index, out var builder))
                {
                    builder = new LlmToolCallBuilder();
                    toolCalls.Add(toolCall.Index, builder);
                }

                builder.Append(toolCall);
            }

            foreach (var part in update.ContentUpdate)
            {
                if (part.Text is { Length: > 0 } delta)
                {
                    text.Append(delta);
                    yield return new LlmTextDelta(delta);
                }
            }
        }

        trace?.SetTag("gen_ai.response.finish_reasons", finishReason?.ToString());
        var turn = CompleteTurn(text.ToString(), finishReason, toolCalls.Values);
        trace?.Complete(trace.CapturePayloads
            ? SerializeMessage(turn.ToolMessage ?? ChatMessage.CreateAssistantMessage(turn.Text))
            : null);
        yield return turn;
    }

    private static string SerializeMessage(ChatMessage message) => ModelReaderWriter.Write(message).ToString();

    private async ValueTask<bool> ReadNextAsync(
        IAsyncEnumerator<StreamingChatCompletionUpdate> stream,
        CancellationToken cancellationToken)
    {
        try
        {
            return await UsagePolicy.ReadAsync(stream, meter);
        }
        catch (AgentException)
        {
            throw;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new AgentException(
                "Сервис OpenAI не смог обработать запрос аналитики.",
                502,
                exception);
        }
    }

    private static LlmTurn CompleteTurn(
        string text,
        ChatFinishReason? finishReason,
        ICollection<LlmToolCallBuilder> toolCalls)
    {
        if (finishReason == ChatFinishReason.Stop)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new AgentException("Модель завершила запрос без текстового ответа.", 502);
            }

            return new LlmTurn(text);
        }

        if (finishReason == ChatFinishReason.ToolCalls)
        {
            if (toolCalls.Count == 0)
            {
                throw new AgentException(
                    "Модель сообщила о вызове инструментов, но не вернула сами вызовы.",
                    502);
            }

            var message = new AssistantChatMessage(toolCalls.Select(call => call.Build()));
            if (text.Length > 0)
            {
                message.Content.Add(ChatMessageContentPart.CreateTextPart(text));
            }

            return new LlmTurn(text, message);
        }

        throw new AgentException(
            finishReason is null
                ? "Поток OpenAI оборвался без признака завершения."
                : $"OpenAI завершил генерацию с причиной {finishReason}.",
            502);
    }
}
