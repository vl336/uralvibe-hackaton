using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Evaluations.Constants;
using HrAssistant.Features.Evaluations.Helpers;
using HrAssistant.Features.Evaluations.Models;
using HrAssistant.Features.Evaluations.Validation;

namespace HrAssistant.Features.Evaluations.Services;

internal sealed class AnswerJudge(IJudgeClient client)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public string Model => client.Model;

    public async Task<(JudgeVerdict Verdict, string? Failure)> EvaluateAsync(
        ReferenceCase item, AiAgentResult answer, CancellationToken cancellationToken)
    {
        (IReadOnlyList<QueryDataSet> charts, string? chartError) =
            item.Intent == "chart" ? ChartEvidence.Read(answer) : ([], null);
        var input = BuildInput(item, answer, charts);
        var verdict = await client.JudgeAsync(Prompts.Judge, input, cancellationToken);

        var failure = CheckData(item, answer) ?? chartError;
        if (failure is not null)
        {
            return (verdict, failure);
        }

        if (!verdict.IntentMatches || !verdict.MeaningMatches)
        {
            return (verdict, verdict.Reason);
        }

        return (verdict, ReferenceAnswerValidator.FindMismatch(
            item.Columns ?? [], item.Rows ?? [], verdict.ObservedRows));
    }

    private static string? CheckData(ReferenceCase item, AiAgentResult answer)
    {
        if (!item.RequiresData && (answer.ExecutedSql.Count > 0 || answer.DataSets.Count > 0))
        {
            return "Вместо уточнения или отказа агент выполнил SQL.";
        }

        if (item.RequiresData && answer.NeedsClarification)
        {
            return "Вместо ответа по данным агент задал уточняющий вопрос.";
        }

        if (item.RequiresData && !answer.DataSets.Any(set => set.Rows.Count > 0))
        {
            return answer.ExecutedSql.Count == 0
                ? "Агент не выполнил ни одного SQL-запроса для ответа по данным."
                : $"Выполнено запросов — {answer.ExecutedSql.Count}. Нет ни одного непустого набора данных.";
        }

        return null;
    }

    // Эталонные значения остаются в программе, чтобы судья не подставил их вместо ответа агента.
    private static string BuildInput(ReferenceCase item, AiAgentResult answer, IReadOnlyList<QueryDataSet> charts) =>
        JsonSerializer.Serialize(new
        {
            item.Question,
            reference = new { item.Intent, item.Columns, item.Note, item.Expected, item.Sql },
            candidate = new
            {
                answer.Answer,
                answer.NeedsClarification,
                answer.ExecutedSql,
                dataSets = charts.Select(set => new { set.DataSetId, set.Columns, set.Rows, set.Truncated })
            }
        }, JsonOptions);
}
