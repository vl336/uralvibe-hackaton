using System.ClientModel.Primitives;

namespace HrAssistant.Infrastructure.Llm;

// У SDK один HTTP-конвейер. Счётчик привязан к конкретному чтению потока, включая повторы SDK.
internal sealed class UsagePolicy : PipelinePolicy
{
    private static readonly AsyncLocal<AnswerUsage?> Current = new();

    public static async ValueTask<bool> ReadAsync<T>(IAsyncEnumerator<T> stream, AnswerUsage usage)
    {
        Current.Value = usage;
        try
        {
            return await stream.MoveNextAsync();
        }
        finally
        {
            Current.Value = null;
        }
    }

    public override void Process(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int index)
    {
        Current.Value?.StartCall();
        ProcessNext(message, pipeline, index);
    }

    public override ValueTask ProcessAsync(PipelineMessage message, IReadOnlyList<PipelinePolicy> pipeline, int index)
    {
        Current.Value?.StartCall();
        return ProcessNextAsync(message, pipeline, index);
    }
}
