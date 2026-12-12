using System.Diagnostics;

namespace HrAssistant.Features.Common.Telemetry;

internal sealed class AgentTraceFactory(bool captureTools, bool captureModel)
{
    private static readonly ActivitySource Source = new(AgentTrace.SourceName);

    public AgentTrace? StartAgent(string question, CancellationToken cancellationToken)
    {
        // Корень агента отделён от HTTP-трассы, которую этот экспортёр не отправляет.
        var previous = Activity.Current;
        try
        {
            Activity.Current = null;
            var trace = Start("analytics.agent", "agent", default, cancellationToken, captureModel);
            trace?.SetInput(question);
            return trace;
        }
        finally
        {
            Activity.Current = previous;
        }
    }

    public AgentTrace? StartTool(string name, ActivityContext parent, CancellationToken cancellationToken) =>
        Start(name, "tool", parent, cancellationToken, captureTools);

    public AgentTrace? StartGeneration(ActivityContext parent, CancellationToken cancellationToken) =>
        Start("openai.chat", "generation", parent, cancellationToken, captureModel);

    private static AgentTrace? Start(
        string name, string type, ActivityContext parent, CancellationToken cancellationToken, bool capturePayloads)
    {
        var activity = Source.StartActivity(name, ActivityKind.Internal, parent);
        if (activity is null)
        {
            return null;
        }

        activity.SetTag("langfuse.observation.type", type);
        return new AgentTrace(activity, cancellationToken, capturePayloads);
    }
}
