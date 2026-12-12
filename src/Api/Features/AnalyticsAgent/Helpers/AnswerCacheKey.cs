using System.Security.Cryptography;
using System.Text.Json;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Helpers;

namespace HrAssistant.Features.AnalyticsAgent.Helpers;

internal static class AnswerCacheKey
{
    public static string? Create(
        Guid ownerId, string? scope, string role, string? dataVersion,
        string question, IReadOnlyList<ConversationTurn> history)
    {
        var normalized = QuestionNormalizer.Normalize(question);
        if (string.IsNullOrEmpty(scope) || string.IsNullOrEmpty(dataVersion) || normalized.Length == 0)
        {
            return null;
        }

        // Последовательные повторы не меняют исходный контекст вопроса.
        var turns = history.Select(turn => new ConversationTurn(
            QuestionNormalizer.Normalize(turn.Question), turn.Answer)).ToArray();
        var count = turns.Length;
        while (count > 0 && turns[count - 1].Question == normalized)
        {
            count--;
        }

        var input = new { ownerId, scope, role, dataVersion, normalized, history = turns.Take(count) };
        return "v1:" + Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(input)));
    }
}
