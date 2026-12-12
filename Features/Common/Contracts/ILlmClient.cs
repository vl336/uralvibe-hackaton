using OpenAI.Chat;

namespace HrAssistant.Features.Common.Contracts;

internal interface ILlmClient
{
    string Model { get; }

    IAsyncEnumerable<LlmStreamUpdate> StreamAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ChatTool> tools,
        CancellationToken cancellationToken);
}
