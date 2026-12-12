using System.Text.Json.Nodes;
using HrAssistant.Features.AnalyticsAgent.Configs;
using HrAssistant.Features.AnalyticsAgent.Helpers;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.AnalyticsAgent.Services;
using HrAssistant.Features.AnalyticsAgent.Services.DataAccess;
using HrAssistant.Features.AnalyticsAgent.Validation;
using HrAssistant.Features.DeterministicSql.Models;
using Microsoft.Extensions.Options;
using SQLitePCL;

namespace HrAssistant.Features.DeterministicSql.Services;

internal sealed class FixtureDatabase
{
    private static readonly IReadOnlyDictionary<string, string[]> AllowedColumns = new Dictionary<string, string[]>
    {
        ["f_hc_month"] = ["rep_dt", "ou_id", "hc", "cat_cd"],
        ["f_assign"] = ["asg_id", "ou_id", "pos_id", "dt_beg", "dt_end"],
        ["f_move"] = ["ou_from", "mv_dt", "mv_type", "reason_cd"],
        ["d_term_reason"] = ["reason_cd", "is_vol"],
        ["d_pos"] = ["pos_id", "cat_cd"],
        ["d_cat"] = ["cat_cd", "cat_nm"],
        ["v_org_path"] = ["ou_id", "ou_name", "div_ou_id", "div_name", "ent_ou_id", "ent_name", "shop_ou_id", "shop_name"]
    };

    private readonly ConnectionFactory connectionFactory;
    private readonly SemanticCatalog catalog;
    private readonly QuerySchema schema = new();

    public FixtureDatabase()
    {
        var options = Options.Create(new DatabaseConfig());
        connectionFactory = new ConnectionFactory(options);
        catalog = new SemanticCatalog(options);
        foreach (var (id, fields) in AllowedColumns)
        {
            var table = (JsonObject)catalog.Tables[id].DeepClone();
            var columns = table.Fields("columns");
            foreach (var column in columns.Select(entry => entry.Key).Except(fields).ToArray()) columns.Remove(column);
            schema.Include(table);
        }
    }

    public object?[][] Execute(CompiledQuery query, CancellationToken cancellationToken = default)
    {
        using var connection = connectionFactory.Open(cancellationToken);
        // Произвольный SQL production-пути использует лимит 0. DSL передаёт ограниченное число параметров.
        raw.sqlite3_limit(connection.Handle, raw.SQLITE_LIMIT_VARIABLE_NUMBER, 128);
        using var command = query.CreateCommand(connection);
        command.CommandText = SqlQueryValidator.Normalize(command.CommandText);
        new SqlQueryValidator(schema, catalog).Validate(command);
        using var reader = command.ExecuteReader();
        var rows = new List<object?[]>();
        while (reader.Read())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = Enumerable.Range(0, reader.FieldCount).Select(index => reader.IsDBNull(index) ? null : reader.GetValue(index));
            rows.Add(row.ToArray());
        }

        return rows.ToArray();
    }
}
