using System.Security.Cryptography;
using System.Text.Json;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Helpers;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class AnswerCacheKey
{
    public static string? Create(
        Guid ownerId, string? scope, string role, string? dataVersion, DateOnly today,
        string question, IReadOnlyList<ConversationTurn> history)
    {
        var normalized = QuestionNormalizer.Normalize(question);
        if (string.IsNullOrEmpty(scope) || string.IsNullOrEmpty(dataVersion) || normalized.Length == 0)
        {
            return null;
        }

        var turns = history.Select(turn => turn with { Question = QuestionNormalizer.Normalize(turn.Question) });
        var input = new { ownerId, scope, role, dataVersion, today, normalized, history = turns };
        return "v3:" + Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(input)));
    }
}
