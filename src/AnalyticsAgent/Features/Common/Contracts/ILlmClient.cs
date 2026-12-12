using System.Diagnostics;
using OpenAI.Chat;

namespace HrAssistant.Features.Common.Contracts;

internal interface ILlmClient
{
    string Model { get; }

    IAsyncEnumerable<LlmStreamUpdate> StreamAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ChatTool> tools,
        ActivityContext traceContext,
        CancellationToken cancellationToken);
}
