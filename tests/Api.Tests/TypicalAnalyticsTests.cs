using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Evaluations.Services;
using HrAssistant.Features.Evaluations.Validation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenAI.Chat;
using Xunit;

namespace Api.Tests;

public sealed partial class TypicalAnalyticsTests
{
    // Only the provider is scripted. Native JSON binding, agent, access checks, SQLite and rendering are real.
    public static IEnumerable<object[]> Questions() => new EvaluationSuite().Select([]).Select(c => new object[] { c.Id });

    [Theory]
    [MemberData(nameof(Questions))]
    public async Task RunOpenQuestion(string id)
    {
        var reference = new EvaluationSuite().Select([id]).Single();
        var (tool, args, columns) = CallFor(id);
        var model = new ToolChoice(tool, args);
        using var provider = Container(model);
        using var scope = provider.CreateScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        Task<AiAgentResult> Ask() => agent.AskAsync(reference.Question, [], CancellationToken.None);

        // These reference answers expose or silently omit a group below the project's mandatory threshold.
        if (id is "Q09" or "Q22")
        {
            var error = await Assert.ThrowsAsync<AgentException>(Ask);
            Assert.Equal(403, error.StatusCode);
            Assert.Contains("не менее 5", error.Message);
            Assert.Equal(1, model.Calls);
            return;
        }

        var answer = await Ask();
        Assert.Equal(id == "Q27" ? 2 : 1, model.Calls);
        if (!reference.RequiresData)
        {
            Assert.Equal(reference.Intent == "clarify", answer.NeedsClarification);
            Assert.Empty(answer.DataSets);
            Assert.Empty(answer.ExecutedSql);
            return;
        }

        var data = Assert.Single(answer.DataSets);
        Assert.Single(answer.ExecutedSql);
        Assert.False(data.Truncated);
        var observed = data.Rows.Select(row => columns.Split(' ').Select(key => row[key].ToString()).ToArray()).ToArray();
        Assert.Null(ReferenceAnswerValidator.FindMismatch(reference.Columns!, reference.Rows!, observed));
        if (reference.Intent == "chart")
        {
            using var spec = JsonDocument.Parse(answer.Answer.Split('`')[3]["recharts".Length..]);
            Assert.Equal(data.DataSetId, spec.RootElement.GetProperty("dataSetId").GetString());
            var chart = spec.RootElement.GetProperty("chartSpec");
            Assert.Contains(chart.GetProperty("categoryKey").GetString(), data.Columns);
            Assert.Contains(Assert.IsType<string>(chart.GetProperty("series")[0].GetProperty("dataKey").GetString()), data.NumericColumns);
        }
        else if (reference.Intent == "table" && id != "Q27") Assert.Contains("| ---", answer.Answer);
        else if (reference.Intent == "text") Assert.Contains(observed[0][0].Replace('.', ','), answer.Answer);
    }

    [Fact]
    public async Task ShareChartUsesPercent()
    {
        var answer = await ChartAnswer(Workforce(breakdown: "PersonnelCategory", measure: "HeadcountShare", presentation: "Chart"));
        using var chart = ReadChart(answer.Answer);
        var series = chart.RootElement.GetProperty("chartSpec").GetProperty("series")[0];
        Assert.Equal("share_pct", series.GetProperty("dataKey").GetString());
        Assert.Contains("%", series.GetProperty("label").GetString());
        var workers = Assert.Single(Assert.Single(answer.DataSets).Rows, row => row["personnel_category"].GetString() == "Рабочие");
        Assert.Equal(49.6m, workers["share_pct"].GetDecimal());
    }

    [Theory]
    [InlineData("YearEnds", "2024-01-01", "2024 — 2025", "2026")]
    [InlineData("Monthly", "2026-01-01", "2026-01-31 — 2026-11-30", "2026-12-31")]
    public async Task MissingSnapshotsAreExplicit(string breakdown, string start, string period, string missing)
    {
        var answer = await ChartAnswer(Workforce(breakdown: breakdown, start: start, end: "2026-12-31", presentation: "Chart"));
        using var json = ReadChart(answer.Answer);
        var spec = json.RootElement.GetProperty("chartSpec");
        Assert.Contains(period, spec.GetProperty("title").GetString());
        Assert.Contains($"Нет снимков за {missing}", spec.GetProperty("subtitle").GetString());
        Assert.Contains($"Нет снимков за {missing}", answer.Answer.Split('`')[0]);
    }

    [Fact]
    public async Task CompleteYearRetainsAllMonths()
    {
        var answer = await ChartAnswer(Workforce(breakdown: "Monthly", start: "2025-01-01", end: "2025-12-31", presentation: "Chart"));
        using var json = ReadChart(answer.Answer);
        var spec = json.RootElement.GetProperty("chartSpec");
        Assert.Equal(12, Assert.Single(answer.DataSets).Rows.Count);
        Assert.False(spec.TryGetProperty("subtitle", out _));
        Assert.Equal("headcount", spec.GetProperty("series")[0].GetProperty("dataKey").GetString());
    }

    private static JsonDocument ReadChart(string answer) =>
        JsonDocument.Parse(answer.Split("```recharts")[1].Split("```")[0]);

    private static async Task<AiAgentResult> ChartAnswer(object args)
    {
        using var provider = Container(new ToolChoice("get_workforce", args));
        using var scope = provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAiAgent>().AskAsync("Построй график", [], default);
    }

    [Fact]
    public async Task SpecializedToolsHonorScopeAndGrants()
    {
        var (tool, args, _) = CallFor("Q01");
        var model = new ToolChoice(tool, args);
        var denied = AnalyticsAccess.Company with { Grants = [new("f_move", ["mv_dt"], ["hire_count"])] };
        using var provider = Container(model, denied);
        using var scope = provider.CreateScope();
        var agent = scope.ServiceProvider.GetRequiredService<IAiAgent>();
        var exception = await Assert.ThrowsAsync<AgentException>(() => agent.AskAsync("Численность ТМК", [], default));
        Assert.Equal(403, exception.StatusCode);

        var limited = new AnalyticsAccess(false, [new(102, true)]);
        var unspecified = new ToolChoice("get_workforce", Workforce());
        using var limitedProvider = Container(unspecified, limited);
        using var limitedScope = limitedProvider.CreateScope();
        var result = await limitedScope.ServiceProvider.GetRequiredService<IAiAgent>().AskAsync("Численность", [], default);
        Assert.Equal(1876, Assert.Single(Assert.Single(result.DataSets).Rows)["headcount"].GetInt32());
    }

    private static ServiceProvider Container(ILlmClient model, AnalyticsAccess? access = null, TimeProvider? clock = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddLogging();
        services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
        if (clock is not null) services.AddSingleton(clock);
        services.AddSingleton<IAnalyticsAccessProvider>(new FixedAnalyticsAccess(access ?? AnalyticsAccess.Company));
        services.AddSingleton(model);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static object[] Filters(params (string Field, string Value)[] terms) =>
        terms.Select(pair => (object)new { field = pair.Field, value = pair.Value }).ToArray();

    private static object Workforce(object[]? filters = null, string breakdown = "Total", string measure = "Headcount",
        string? start = null, string? end = null, int? top = null, string presentation = "Auto") =>
        new { filters = filters ?? [], breakdown, measure, start, end, top, presentation };

    private static (string?, object, string) CallFor(string id)
    {
        const string start = "2025-01-01", end = "2025-12-31";
        static object Moves(string measure, object[] filters, string start, string end, string presentation = "Auto") =>
            new { measure, filters, start, end, presentation };
        static object Pay(string measure, object[] filters, bool by_grade = false) =>
            new { measure, filters, by_grade, as_of = (string?)null, presentation = by_grade ? "Table" : "Auto" };
        static object Vac(string measure, object[] filters, bool by_enterprise = false,
            string? start = null, string? end = null, string presentation = "Auto") =>
            new { measure, filters, by_enterprise, start, end, presentation };
        var tmk = Filters(("Enterprise", "ТМК"));
        var smk = Filters(("Enterprise", "СМК"));
        var suk = Filters(("Enterprise", "СУК"));
        var ugok = Filters(("Enterprise", "Уральский ГОК"));
        var ural = Filters(("Division", "Дивизион «Урал»"));
        return id switch
        {
            "Q01" => ("get_workforce", Workforce(tmk), "headcount"),
            "Q02" => ("get_workforce", Workforce(Filters(("OrganizationType", "REPAIR"))), "headcount"),
            "Q03" => ("get_workforce", Workforce(Filters(("Shop", "Доменный цех"), ("Enterprise", "СМК")), end: end), "headcount"),
            "Q04" => ("get_workforce", Workforce(Filters(("Sex", "Ж"), ("Enterprise", "УК"))), "headcount"),
            "Q05" => ("get_workforce", Workforce(breakdown: "PersonnelCategory", presentation: "Table"), "personnel_category headcount"),
            "Q06" => ("get_workforce", Workforce(suk, "Monthly", start: start, end: end, presentation: "Chart"), "report_date headcount"),
            "Q07" => ("get_workforce", Workforce(Filters(("Shop", "Конвертерный цех"), ("Enterprise", "ТМК")), "YearEnds",
                start: "2024-12-31", end: end, presentation: "Table"), "report_date headcount"),
            "Q08" => ("get_workforce", Workforce(ural, "YearEnds", start: "2022-01-01", end: end, presentation: "Chart"), "year headcount"),
            "Q09" => ("get_workforce", Workforce(ugok, "Grade", presentation: "Chart"), "grade headcount"),
            "Q10" => ("get_workforce", Workforce(Filters(("Shop", "Прокатный цех"), ("Enterprise", "СМК"), ("PersonnelCategory", "RAB")),
                "PersonnelCategory", "HeadcountShare"), "share_pct"),
            "Q11" => ("get_workforce", Workforce(Filters(("Shop", "Рудоуправление"), ("Enterprise", "УГОК")), measure: "AverageAge"), "average_age"),
            "Q12" => ("get_workforce", Workforce(Filters(("Shop", "Дирекция по персоналу"), ("Education", "higher_education"))), "headcount"),
            "Q13" => ("get_workforce", Workforce(Filters(("Division", "Дивизион «Сибирь»")), "Units", top: 5, presentation: "Table"),
                "enterprise shop organization_unit headcount"),
            "Q14" => ("get_movements", Moves("TerminationCount", tmk, start, end), "termination_count"),
            "Q15" => ("get_movements", Moves("HireCount", smk, "2026-01-01", "2026-06-30"), "hire_count"),
            "Q16" => ("get_turnover", new { filters = suk, whole_company = false, start, end, presentation = "Auto" },
                "turnover_rate voluntary_terminations average_headcount"),
            "Q17" => ("get_movements", Moves("TerminationReasonShare", [], start, end, "Table"), "termination_reason quantity share_pct"),
            "Q18" => ("get_movements", Moves("TransferCount", Filters(("Enterprise", "УРК")), "2024-01-01", "2024-12-31"), "transfer_count"),
            "Q19" => ("get_movements", Moves("PromotedEmployeeCount", ural, start, end), "promoted_employee_count"),
            "Q20" => ("get_workforce", Workforce(tmk, measure: "AverageMonthlyHeadcount", start: start, end: end), "average_monthly_headcount"),
            "Q21" => ("get_compensation", Pay("AverageSalary", Filters(("Enterprise", "УК"), ("PersonnelCategory", "SPEC"))), "average_salary employees"),
            "Q22" => ("get_compensation", Pay("AverageSalary", Filters(("Enterprise", "ТМК"), ("Shop", "Доменный цех")), true), "grade employees average_salary"),
            "Q23" => ("get_compensation", Pay("MonthlySalaryFund", Filters(("Enterprise", "СМК"), ("Shop", "Энергетический цех"))), "monthly_salary_fund"),
            "Q24" => ("get_vacancies", Vac("OpenVacancyCount", ugok), "open_vacancy_count"),
            "Q25" => ("get_vacancies", Vac("AverageVacancyCloseDays", [], true, start, end, "Table"), "enterprise closed average_vacancy_close_days"),
            "Q26" => ("get_vacancies", Vac("ClosedVacancySourceShare", [], start: start, end: end, presentation: "Chart"), "vacancy_source quantity"),
            "Q27" => ("query_analytics", new { metric_id = "headcount", group_by = new[] { "organization_unit", "organization_level", "organization_valid_from" },
                filters = Filters(("organization_valid_from", "2024")), start_date = (string?)null, end_date = (string?)null, top = (int?)null },
                "organization_unit organization_level organization_valid_from headcount"),
            "Q28" => ("get_workforce", Workforce(Filters(("Shop", "Шахта «Восточная»"), ("AgeAbove", "55"))), "headcount"),
            "Q29" => ("get_workforce", Workforce(Filters(("Shop", "Управление по персоналу"))), ""),
            "Q30" => ("get_turnover", new { filters = Filters(), whole_company = false, start = (string?)null, end = (string?)null, presentation = "Auto" }, ""),
            "Q31" or "Q32" => (null, new { }, ""),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
    }

    private sealed class ToolChoice(string? name, object args, ChatToolCall? firstCall = null) : ILlmClient
    {
        public string Model => "scripted";
        public int Calls { get; private set; }
        public string SystemPrompt { get; private set; } = "";

        public async IAsyncEnumerable<LlmStreamUpdate> StreamAsync(IReadOnlyList<ChatMessage> messages,
            IReadOnlyList<ChatTool> tools, ActivityContext traceContext, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.CompletedTask;
            Calls++;
            SystemPrompt = messages[0].Content[0].Text;
            if (Calls == 1 && firstCall is not null)
            {
                yield return new LlmTurn("", new AssistantChatMessage([firstCall]));
            }
            else if (Calls == (firstCall is null ? 1 : 2) && name is not null)
            {
                Assert.Contains(tools, t => t.FunctionName == name);
                var call = ChatToolCall.CreateFunctionToolCall("test", name, BinaryData.FromObjectAsJson(args));
                yield return new LlmTurn("", new AssistantChatMessage([call]));
            }
            else
            {
                if (name != null) Assert.Equal("query_analytics", name);
                yield return new LlmTurn(name == null ? "Доступны только агрегированные данные для чтения." : "Результат готов.");
            }
        }
    }
}
