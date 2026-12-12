using System.Buffers;
using HrAssistant.Features.Common.Exceptions;
using OpenAI.Chat;

namespace HrAssistant.Infrastructure.Llm;

internal sealed class LlmToolCallBuilder
{
    private readonly ArrayBufferWriter<byte> arguments = new();
    private string? id;
    private string? name;

    public void Append(StreamingChatToolCallUpdate update)
    {
        id = update.ToolCallId ?? id;
        name = update.FunctionName ?? name;
        if (update.FunctionArgumentsUpdate is { } fragment)
        {
            arguments.Write(fragment.ToMemory().Span);
        }
    }

    public ChatToolCall Build()
    {
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name) || arguments.WrittenCount == 0)
        {
            throw new AgentException("Модель вернула неполный вызов инструмента.", 502);
        }

        return ChatToolCall.CreateFunctionToolCall(id, name, BinaryData.FromBytes(arguments.WrittenMemory));
    }
}
