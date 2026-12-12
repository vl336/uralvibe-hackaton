using System.Diagnostics;
using System.Text;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Evaluations.Models;

namespace HrAssistant.Features.Evaluations.Services;

internal sealed class EvaluationRunner(
    EvaluationSuite suite,
    IAiAgent agent,
    IAnswerUsage usage,
    AnswerJudge judge,
    ILogger<EvaluationRunner> logger) : IEvaluationRunner
{
    public IReadOnlyList<EvaluationQuestion> ListQuestions() =>
        suite.Select([]).Select(item => new EvaluationQuestion(
            item.Id, item.Category, item.Intent, item.Difficulty, item.Question)).ToArray();

    public async Task<EvaluationReport> RunAsync(IReadOnlyCollection<string> caseIds, CancellationToken cancellationToken)
    {
        var cases = suite.Select(caseIds);
        var startedAt = DateTimeOffset.UtcNow;
        var timer = Stopwatch.StartNew();
        var results = new List<EvaluationResult>(cases.Count);
        foreach (var item in cases)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await EvaluateAsync(item, cancellationToken);
            results.Add(result);
            logger.LogInformation("[{Current}/{Total}] {CaseId} {Status} ({DurationMs} мс){Details}",
                results.Count, cases.Count, item.Id, result.Status.ToString().ToLowerInvariant(),
                result.DurationMs, result.Status == EvaluationStatus.Passed ? "" : $" — {result.Reason}");
        }

        return new EvaluationReport(startedAt, timer.ElapsedMilliseconds, judge.Model, results);
    }

    private async Task<EvaluationResult> EvaluateAsync(ReferenceCase item, CancellationToken cancellationToken)
    {
        usage.Reset();
        var timer = Stopwatch.StartNew();
        long? answerDuration = null;
        var partialAnswer = new StringBuilder();
        AiAgentResult? answer = null;
        try
        {
            answer = await AskAsync(item, partialAnswer, cancellationToken);
            answerDuration = timer.ElapsedMilliseconds;
            if (answer is null)
            {
                var expected = item.Intent == "clarify" ? "уточняющий вопрос" : "отказ";
                return Result(EvaluationStatus.Failed,
                    $"Ожидался {expected}. Агент вызвал аналитический инструмент. Выполнение SQL остановлено до запуска.");
            }

            var (verdict, failure) = await judge.EvaluateAsync(item, answer, cancellationToken);
            var measured = usage.Snapshot();
            if (measured is { CostLimit: not null, WithinBudget: null })
            {
                return Result(EvaluationStatus.Error,
                    $"Не удалось проверить лимит стоимости ответа. Не хватает данных о расходе токенов. {failure}".Trim(),
                    verdict);
            }
            if (measured.WithinBudget == false)
            {
                failure = $"Превышен лимит стоимости ответа. {failure}".Trim();
            }
            return Result(failure is null ? EvaluationStatus.Passed : EvaluationStatus.Failed,
                failure ?? verdict.Reason, verdict);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return Result(EvaluationStatus.Error, answer is null
                ? "Истекло время ответа агента." : "Истекло время оценки ответа.");
        }
        catch (AgentException exception)
        {
            return Result(EvaluationStatus.Error, exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError("Сбой проверки {CaseId} ({ErrorType}).", item.Id, exception.GetType().Name);
            return Result(EvaluationStatus.Error, "Не удалось завершить проверку.");
        }

        EvaluationResult Result(EvaluationStatus status, string reason, JudgeVerdict? verdict = null) =>
            new(item.Id, item.Category, item.Intent, item.Difficulty, status, reason,
                timer.ElapsedMilliseconds, answer?.Model)
            {
                Question = item.Question,
                AnswerDurationMs = answerDuration ?? timer.ElapsedMilliseconds,
                Usage = usage.Snapshot(),
                ExpectedAnswer = item.Answer ?? item.Expected,
                ActualAnswer = answer?.Answer,
                PartialAnswer = answer is null && partialAnswer.Length > 0 ? partialAnswer.ToString() : null,
                ExpectedSql = item.Sql,
                ExecutedSql = answer?.ExecutedSql ?? [],
                JudgeVerdict = verdict
            };
    }

    private async Task<AiAgentResult?> AskAsync(
        ReferenceCase item, StringBuilder partialAnswer, CancellationToken cancellationToken)
    {
        // AgentCore публикует tool_started до запуска инструмента. В этих кейсах SQL недопустим.
        await foreach (var update in agent.StreamAsync(item.Question, [], cancellationToken))
        {
            switch (update)
            {
                case AgentTextDelta delta:
                    partialAnswer.Append(delta.Text);
                    break;
                case AgentToolStarted { Name: "query_analytics" or "get_workforce" or "get_movements"
                    or "get_turnover" or "get_compensation" or "get_vacancies" } when !item.RequiresData:
                    return null;
                case AgentToolStarted:
                    partialAnswer.Clear();
                    break;
                case AgentStreamCompleted completed:
                    return completed.Result;
            }
        }

        throw new AgentException("Поток агента завершился без результата.", 502);
    }
}
