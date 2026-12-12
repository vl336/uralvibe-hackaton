using System.Text.Json;
using HrAssistant.Features.Common.Contracts;

namespace Evaluations;

internal static class EvaluationReportWriter
{
    public static async Task<string> SaveAsync(EvaluationReport report, JsonSerializerOptions json)
    {
        var directory = Directory.CreateDirectory(Path.Combine(FindRoot(), "artifacts", "evaluations"));
        var path = Path.Combine(directory.FullName, $"{report.StartedAt.UtcDateTime:yyyy-MM-dd_HH-mm-ss-fffffff}Z.json");
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(stream, report, json);
        return path;
    }

    public static string Summary(EvaluationReport report, JsonSerializerOptions json) =>
        JsonSerializer.Serialize(new
        {
            report.StartedAt,
            report.DurationMs,
            report.JudgeModel,
            results = report.Results.Select(item => new
            {
                item.Id, item.Category, item.Intent, item.Difficulty, item.Status, item.Reason,
                item.DurationMs, item.AnswerDurationMs, item.Usage, item.AgentModel, item.ExecutedSqlCount
            }),
            report.Total, report.Passed, report.Failed, report.Errors, report.Accuracy
        }, json);

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "HrAssistant.slnx")))
            {
                return dir.FullName;
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
