using HrAssistant.Features.AnalyticsAgent.Exceptions;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Services.DataAccess;

internal sealed class QueryBreakdown(MetricSource source, QueryParameters parameters)
{
    private readonly HashSet<string> joins = [];
    private string unit = "org";

    public string From => $"{source.Table} f " + string.Join(" ", joins);
    public string UnitId => $"{unit}.ou_id";

    public void IncludeOrganizationVersions()
    {
        JoinOrganization();
        // Один и тот же сотрудник может входить в итог своего участка и родительского цеха.
        // Каждое подразделение образует отдельную группу, фильтр доступа остаётся на исходном факте.
        joins.Add("JOIN d_org node ON node.ou_id IN (org.ou_id, org.shop_ou_id, org.ent_ou_id, org.div_ou_id)");
        unit = "node";
    }

    public string Scope(AnalyticsAccess access)
    {
        if (access.Organizations.Any(x => x.IncludeChildren)) JoinOrganization();
        return ScopePredicate(access, source.Organization, "org");
    }

    public static string ScopePredicate(AnalyticsAccess access, string organization, string path)
    {
        if (access.AllOrganizations) return "1";

        var direct = string.Join(",", access.Organizations.Select(x => x.OrganizationUnitId));
        var included = string.Join(",", access.Organizations.Where(x => x.IncludeChildren).Select(x => x.OrganizationUnitId));
        var exact = $"{organization} IN ({direct})";
        if (included.Length == 0)
        {
            return exact;
        }

        return $"({exact} OR {path}.shop_ou_id IN ({included}) OR {path}.ent_ou_id IN ({included}) OR {path}.div_ou_id IN ({included}))";
    }

    public string Filter(AnalyticsFilter filter)
    {
        var value = filter.Value.Trim();
        if (filter.Field == "organization_valid_from" && value.Length == 4)
        {
            return $"substr({Field(filter.Field)}, 1, 4) = {parameters.Bind(value)}";
        }
        if (filter.Field == "education" && value == "higher_education" && source.Table == "f_assign")
        {
            JoinEmployee();
            return "emp.edu_cd IN ('E3','E4','E5')";
        }

        if (filter.Field is "age_above" or "age_below" && source.Table == "f_assign" &&
            int.TryParse(value, out var age) && age is >= 0 and <= 120)
        {
            JoinEmployee();
            var op = filter.Field == "age_above" ? ">" : "<";
            return $"{MetricSources.YearsSince("birth_dt", source.Date)} {op} {age}";
        }

        var expression = Field(filter.Field, useCode: true);
        return $"{expression} = {parameters.Bind(value)}";
    }

    public string Field(string field, bool useCode = false)
    {
        switch (field)
        {
            case "division": return OrganizationField("div_name");
            case "enterprise": return OrganizationField("ent_name");
            case "shop": return OrganizationField("shop_name");
            case "unit": return OrganizationField("ou_name");
            case "organization_unit" or "organization_level" or "organization_valid_from":
                JoinOrganization();
                return field switch
                {
                    "organization_unit" => $"{unit}.ou_name",
                    "organization_level" => $"{unit}.ou_lvl",
                    _ => $"{unit}.dt_beg"
                };
            case "organization_type": return OrganizationField("ou_type");
            case "report_date" when source.Table is "f_hc_month" or "f_assign": return source.Date;
            case "event_date" when source.Table == "f_move": return source.Date;
            case "vacancy_open_date" when source.Table == "f_vacancy": return "f.open_dt";
            case "vacancy_close_date" when source.Table == "f_vacancy": return "f.close_dt";
            case "year": return $"substr({source.Date}, 1, 4)";
            case "month": return $"substr({source.Date}, 1, 7)";
            case "grade" when source.Table != "f_move": return "f.grade_cd";
            case "sex" when source.Table == "f_hc_month": return "f.sex";
            case "sex" or "city" or "education" when source.Table == "f_assign":
                JoinEmployee();
                return field == "education" ? "emp.edu_cd" : $"emp.{field}";
            case "employment_type" when source.Table == "f_assign":
                if (useCode) return "f.emp_type";
                joins.Add("JOIN d_emp_type employment ON employment.emp_type = f.emp_type");
                return "employment.emp_type_nm";
            case "personnel_category" when source.Table != "f_move":
                var category = source.Table == "f_hc_month" ? "f.cat_cd" : "pos.cat_cd";
                if (source.Table != "f_hc_month")
                {
                    joins.Add("JOIN d_pos pos ON pos.pos_id = f.pos_id");
                }
                if (useCode) return category;
                joins.Add($"JOIN d_cat cat ON cat.cat_cd = {category}");
                return "cat.cat_nm";
            case "termination_reason" when source.Table == "f_move":
                if (useCode) return "f.reason_cd";
                JoinReason();
                return "reason.reason_nm";
            case "vacancy_source" when source.Table == "f_vacancy":
                if (useCode) return "f.src";
                joins.Add("JOIN d_vac_src channel ON channel.src = f.src");
                return "channel.src_nm";
            case "position" when source.Table is "f_assign" or "f_vacancy":
                joins.Add("JOIN d_pos pos ON pos.pos_id = f.pos_id");
                return "pos.pos_nm";
            default:
                throw new SqlValidationException("Разрез или фильтр недоступен для этой метрики. Выберите допустимое измерение.");
        }
    }

    public void JoinEmployee() => joins.Add("JOIN d_emp emp ON emp.emp_id = f.emp_id");
    public void JoinReason() => joins.Add("JOIN d_term_reason reason ON reason.reason_cd = f.reason_cd");

    private string OrganizationField(string column)
    {
        JoinOrganization();
        return $"org.{column}";
    }

    private void JoinOrganization() => joins.Add($"JOIN v_org_path org ON org.ou_id = {source.Organization}");
}
