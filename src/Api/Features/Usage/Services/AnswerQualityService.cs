using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Usage.Configs;
using HrAssistant.Features.Usage.Constants;
using HrAssistant.Features.Usage.Repositories;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.Usage.Services;

internal sealed class AnswerQualityService(
    JudgmentRepository judgments,
    IJudgeClient judge,
    TimeProvider clock,
    IOptions<UsageJudgeConfig> options,
    ILogger<AnswerQualityService> logger)
{
    private static readonly JsonSerializerOptions PayloadOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic, UnicodeRanges.GeneralPunctuation)
    };

    public async Task<bool> EvaluateNextAsync(CancellationToken cancellationToken)
    {
        var config = options.Value;
        var timeout = TimeSpan.FromSeconds(Math.Clamp(config.TimeoutSeconds, 1, 150));
        var now = clock.GetUtcNow();
        await judgments.ExpireAsync(now - timeout - TimeSpan.FromMinutes(1), now, cancellationToken);
        var candidate = await judgments.NextAsync(cancellationToken);
        if (candidate is null)
        {
            return false;
        }

        var context = await judgments.ContextAsync(candidate, cancellationToken);
        var input = JsonSerializer.Serialize(new
        {
            context = context.AsEnumerable().Reverse().Select(turn => new
            {
                question = Clip(turn.Question, 1000),
                answer = Clip(turn.Answer, 500)
            }),
            question = Clip(candidate.Question, 4000),
            answer = Clip(candidate.Answer, 12000)
        }, PayloadOptions);
        if (!await judgments.TryClaimAsync(candidate.RunId, clock.GetUtcNow(), config.MaxCallsPerDay, cancellationToken))
        {
            return false;
        }

        var correct = await JudgeAsync(input, timeout, cancellationToken);
        await judgments.CompleteAsync(candidate.RunId, correct, clock.GetUtcNow(), cancellationToken);
        return true;
    }

    private async Task<bool?> JudgeAsync(string input, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            var verdict = await judge.JudgeAsync(QualityPrompt.Instructions, input, deadline.Token);
            return verdict.IntentMatches && verdict.MeaningMatches;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Не удалось оценить ответ агента. Тип ошибки {ErrorType}.", exception.GetType().Name);
            return null;
        }
    }

    private static string Clip(string value, int limit) =>
        value.Length <= limit ? value : value[..limit] + "…";
}
