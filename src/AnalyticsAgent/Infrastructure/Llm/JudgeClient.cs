using System.Text.Json;
using System.Text.Json.Schema;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using OpenAI.Chat;

namespace HrAssistant.Infrastructure.Llm;

internal sealed class JudgeClient(ChatClient? chatClient, string model, TimeSpan timeout) : IJudgeClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly ChatResponseFormat VerdictFormat = ChatResponseFormat.CreateJsonSchemaFormat(
        "judge_verdict",
        BinaryData.FromString(JsonOptions.GetJsonSchemaAsNode(typeof(JudgeVerdict),
            new JsonSchemaExporterOptions { TreatNullObliviousAsNonNullable = true }).ToJsonString()),
        jsonSchemaIsStrict: true);

    public string Model { get; } = model;

    public async Task<JudgeVerdict> JudgeAsync(string instructions, string input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (chatClient is null)
        {
            throw new AgentException("Для оценки настройте AnalyticsAgent:OpenAIApiKey.");
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        ChatCompletion completion;
        try
        {
            completion = await chatClient.CompleteChatAsync(
                [ChatMessage.CreateSystemMessage(instructions), ChatMessage.CreateUserMessage(input)],
                new ChatCompletionOptions { ResponseFormat = VerdictFormat },
                deadline.Token);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new AgentException("Не удалось получить оценку модели.", 502, exception);
        }

        return ReadVerdict(completion);
    }

    private static JudgeVerdict ReadVerdict(ChatCompletion completion)
    {
        if (completion.FinishReason != ChatFinishReason.Stop || !string.IsNullOrEmpty(completion.Refusal)
            || completion.Content is not [{ Text: { Length: > 0 } text }])
        {
            throw new AgentException("Модель не завершила оценку ответа.", 502);
        }

        try
        {
            var verdict = JsonSerializer.Deserialize<JudgeVerdict>(text, JsonOptions);
            if (verdict is null || string.IsNullOrWhiteSpace(verdict.Reason)
                || verdict.ObservedRows.Any(row => row is null || row.Any(cell => cell is null)))
            {
                throw new AgentException("Модель вернула неполную оценку ответа.", 502);
            }

            return verdict;
        }
        catch (JsonException exception)
        {
            throw new AgentException("Оценка модели не соответствует ожидаемому формату.", 502, exception);
        }
    }
}
