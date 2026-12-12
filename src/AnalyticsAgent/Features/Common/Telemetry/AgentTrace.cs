using System.Diagnostics;

namespace HrAssistant.Features.Common.Telemetry;

internal sealed class AgentTrace(Activity activity, CancellationToken cancellationToken, bool capturePayloads) : IDisposable
{
    internal const string SourceName = "HrAssistant.AnalyticsAgent";

    internal ActivityContext Context => activity.Context;
    internal bool CapturePayloads => capturePayloads;

    internal void SetTag(string key, object? value) => activity.SetTag(key, value);

    internal void SetInput(string input) => SetPayload("input", input);

    internal void Complete(string? output, bool succeeded = true)
    {
        if (output is not null)
        {
            SetPayload("output", output);
        }

        activity.SetStatus(succeeded ? ActivityStatusCode.Ok : ActivityStatusCode.Error);
    }

    private void SetPayload(string field, string value)
    {
        if (!capturePayloads)
        {
            return;
        }

        SetTag($"langfuse.observation.{field}", value);
        if (activity.ParentSpanId == default)
        {
            SetTag($"langfuse.trace.{field}", value);
        }
    }

    public void Dispose()
    {
        if (activity.Status == ActivityStatusCode.Unset)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                SetTag("langfuse.observation.metadata.cancelled", true);
            }
            else
            {
                activity.SetStatus(ActivityStatusCode.Error);
            }
        }

        activity.Dispose();
    }
}
