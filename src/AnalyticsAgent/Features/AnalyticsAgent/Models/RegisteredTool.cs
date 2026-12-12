using Microsoft.Extensions.AI;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record RegisteredTool(AIFunction Function, ChatTool Definition, bool CatalogDetails)
{
    public bool IsAvailable(ToolExecutionContext context) =>
        context.Access.IsAllowed && (!CatalogDetails || context.Access.Grants.Count == 0);
}
