using System.Diagnostics;

namespace HrAssistant.Features.Common.Telemetry;

internal sealed class AgentTrace(Activity activity, CancellationToken cancellationToken) : IDisposable
{
    internal const string SourceName = "HrAssistant.AnalyticsAgent";

    private static readonly ActivitySource Source = new(SourceName);

    internal ActivityContext Context => activity.Context;

    internal static AgentTrace? StartAgent(CancellationToken cancellationToken)
    {
        // The Langfuse exporter sends its own root and its OpenAI and tool spans.
        var previousActivity = Activity.Current;
        try
        {
            Activity.Current = null;
            return Start("analytics.agent", "agent", default, cancellationToken);
        }
        finally
        {
            Activity.Current = previousActivity;
        }
    }

    internal static AgentTrace? Start(
        string name,
        string observationType,
        ActivityContext parent,
        CancellationToken cancellationToken)
    {
        var activity = Source.StartActivity(name, ActivityKind.Internal, parent);
        if (activity is null)
        {
            return null;
        }

        activity.SetTag("langfuse.observation.type", observationType);
        return new AgentTrace(activity, cancellationToken);
    }

    internal void SetTag(string key, object? value) => activity.SetTag(key, value);

    internal void Complete(bool succeeded = true) =>
        activity.SetStatus(succeeded ? ActivityStatusCode.Ok : ActivityStatusCode.Error);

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
                Complete(succeeded: false);
            }
        }

        activity.Dispose();
    }
}
