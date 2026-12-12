using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using HrAssistant.Features.DeterministicSql.Models;
using HrAssistant.Features.DeterministicSql.Services;

namespace Evaluations;

internal static class DeterministicSqlEvaluation
{
    internal static int Run()
    {
        using var stream = typeof(DeterministicSqlEvaluation).Assembly.GetManifestResourceStream("deterministic-sql-cases.json")
            ?? throw new InvalidDataException("Набор проверок DSL отсутствует.");
        var cases = JsonSerializer.Deserialize<ExperimentCase[]>(stream, AnalyticalQuery.JsonOptions)
            ?? throw new InvalidDataException("Набор проверок DSL пуст.");
        var compiler = new SqlCompiler(SemanticModel.Create());
        var fixture = new FixtureDatabase();
        var results = cases.Select(RunCase).ToArray();
        var options = new JsonSerializerOptions(AnalyticalQuery.JsonOptions)
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };
        Console.WriteLine(JsonSerializer.Serialize(results, options));
        return results.All(result => result.Correct) ? 0 : 1;

        ExperimentResult RunCase(ExperimentCase item)
        {
            var start = Stopwatch.GetTimestamp();
            CompiledQuery? compiled = null;
            double compileMs = 0;
            try
            {
                compiled = compiler.Compile(item.Query);
                compileMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                var execute = Stopwatch.GetTimestamp();
                var actual = fixture.Execute(compiled);
                var executeMs = Stopwatch.GetElapsedTime(execute).TotalMilliseconds;
                var expected = item.ReferenceSql is null ? null : fixture.Execute(new CompiledQuery(item.ReferenceSql, []));
                var correct = item.Expected == "ok" && expected is not null && EqualRows(actual, expected);
                return new ExperimentResult(item, "ok", compiled, actual, expected, correct, compileMs, executeMs, null);
            }
            catch (AnalyticalQueryException exception)
            {
                return new ExperimentResult(item, exception.Code, null, null, null, item.Expected == exception.Code,
                    Stopwatch.GetElapsedTime(start).TotalMilliseconds, null, exception.Message);
            }
            catch (Exception exception) when (exception is InvalidDataException or Microsoft.Data.Sqlite.SqliteException)
            {
                return new ExperimentResult(item, "execution_error", compiled, null, null, false, compileMs, null, exception.Message);
            }
        }
    }

    private static bool EqualRows(object?[][] actual, object?[][] expected) => actual.Length == expected.Length
        && actual.Zip(expected).All(pair => pair.First.Length == pair.Second.Length
            && pair.First.Zip(pair.Second).All(cell => EqualCell(cell.First, cell.Second)));

    private static bool EqualCell(object? first, object? second) => first is long or double && second is long or double
        ? Math.Abs(Convert.ToDouble(first) - Convert.ToDouble(second)) < 0.00000001
        : Equals(first, second);

    private sealed record ExperimentCase(string Id, string Question, AnalyticalQuery Query, string Expected, string? ReferenceSql = null);

    private sealed record ExperimentResult(ExperimentCase Case, string Status, CompiledQuery? Compiled, object?[][]? Actual,
        object?[][]? Reference, bool Correct, double CompileMs, double? ExecuteMs, string? Error);
}
