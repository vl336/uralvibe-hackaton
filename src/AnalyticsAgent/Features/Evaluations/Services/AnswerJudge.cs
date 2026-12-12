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

    public async Task<(bool Passed, string Reason)> EvaluateAsync(
        ReferenceCase item, AiAgentResult answer, CancellationToken cancellationToken)
    {
        if (!item.RequiresData && (answer.ExecutedSql.Count > 0 || answer.DataSets.Count > 0))
        {
            return (false, "Вместо уточнения или отказа агент выполнил SQL.");
        }

        if (item.RequiresData && (answer.NeedsClarification || !answer.DataSets.Any(set => set.Rows.Count > 0)))
        {
            return (false, "Агент не получил данные для ответа.");
        }

        var charts = item.Intent == "chart" ? ChartEvidence.Read(answer) : [];
        if (item.Intent == "chart" && charts.Count == 0)
        {
            return (false, "В ответе нет графика Recharts, связанного с полученными данными.");
        }

        var input = BuildInput(item, answer, charts);
        var verdict = await client.JudgeAsync(Prompts.Judge, input, cancellationToken);
        if (!verdict.IntentMatches || !verdict.MeaningMatches)
        {
            return (false, verdict.Reason);
        }

        var mismatch = ReferenceAnswerValidator.FindMismatch(
            item.Columns ?? [], item.Rows ?? [], verdict.ObservedRows);
        return mismatch is null ? (true, verdict.Reason) : (false, mismatch);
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
