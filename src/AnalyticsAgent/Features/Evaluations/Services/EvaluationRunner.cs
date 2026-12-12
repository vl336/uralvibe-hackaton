using System.Diagnostics;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Evaluations.Models;

namespace HrAssistant.Features.Evaluations.Services;

internal sealed class EvaluationRunner(
    EvaluationSuite suite,
    IAiAgent agent,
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
            logger.LogInformation("Проверено {Current} из {Total}. Вопрос {CaseId}, время {DurationMs} мс.",
                results.Count, cases.Count, item.Id, result.DurationMs);
        }

        return new EvaluationReport(startedAt, timer.ElapsedMilliseconds, judge.Model, results);
    }

    private async Task<EvaluationResult> EvaluateAsync(ReferenceCase item, CancellationToken cancellationToken)
    {
        var timer = Stopwatch.StartNew();
        AiAgentResult? answer = null;
        try
        {
            answer = await AskAsync(item, cancellationToken);
            if (answer is null)
            {
                return Result(EvaluationStatus.Failed, "Агент запросил SQL для уточнения или отказа. Вызов остановлен.");
            }

            var (passed, reason) = await judge.EvaluateAsync(item, answer, cancellationToken);
            return Result(passed ? EvaluationStatus.Passed : EvaluationStatus.Failed, reason);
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

        EvaluationResult Result(EvaluationStatus status, string reason) =>
            new(item.Id, item.Category, item.Intent, item.Difficulty, status, reason,
                timer.ElapsedMilliseconds, answer?.Model, answer?.ExecutedSql.Count ?? 0);
    }

    private async Task<AiAgentResult?> AskAsync(ReferenceCase item, CancellationToken cancellationToken)
    {
        // AgentCore публикует tool_started до запуска инструмента. В этих кейсах SQL недопустим.
        await foreach (var update in agent.StreamAsync(item.Question, [], cancellationToken))
        {
            if (!item.RequiresData && update is AgentToolStarted { Name: "query_analytics" })
            {
                return null;
            }

            if (update is AgentStreamCompleted completed)
            {
                return completed.Result;
            }
        }

        throw new AgentException("Поток агента завершился без результата.", 502);
    }
}
