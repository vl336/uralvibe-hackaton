namespace HrAssistant.Features.Common.Contracts;

public interface IEvaluationRunner
{
    IReadOnlyList<EvaluationQuestion> ListQuestions();

    Task<EvaluationReport> RunAsync(IReadOnlyCollection<string> caseIds, CancellationToken cancellationToken);
}

public sealed record EvaluationQuestion(string Id, string Category, string Intent, int Difficulty, string Question);

public sealed record EvaluationReport(
    DateTimeOffset StartedAt,
    long DurationMs,
    string JudgeModel,
    IReadOnlyList<EvaluationResult> Results)
{
    public int Total => Results.Count;
    public int Passed => Results.Count(result => result.Status == EvaluationStatus.Passed);
    public int Failed => Results.Count(result => result.Status == EvaluationStatus.Failed);
    public int Errors => Total - Passed - Failed;
    public double Accuracy => Total == 0 ? 0 : (double)Passed / Total;
}

public sealed record EvaluationResult(
    string Id,
    string Category,
    string Intent,
    int Difficulty,
    EvaluationStatus Status,
    string Reason,
    long DurationMs,
    string? AgentModel)
{
    public required string Question { get; init; }
    public string? ExpectedAnswer { get; init; }
    public string? ActualAnswer { get; init; }
    public string? PartialAnswer { get; init; }
    public string? ExpectedSql { get; init; }
    public IReadOnlyList<string> ExecutedSql { get; init; } = [];
    public int ExecutedSqlCount => ExecutedSql.Count;
    public JudgeVerdict? JudgeVerdict { get; init; }
    public long AnswerDurationMs { get; init; }
    public ModelUsage? Usage { get; init; }
}

public enum EvaluationStatus { Passed, Failed, Error }
