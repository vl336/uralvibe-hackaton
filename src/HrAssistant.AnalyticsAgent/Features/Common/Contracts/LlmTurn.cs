using OpenAI.Chat;

namespace HrAssistant.Features.Common.Contracts;

internal abstract record LlmStreamUpdate;

internal sealed record LlmTextDelta(string Text) : LlmStreamUpdate;

internal sealed record LlmTurn(string Text, AssistantChatMessage? ToolMessage = null) : LlmStreamUpdate;
