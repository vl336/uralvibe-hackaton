using HrAssistant.Features.DeterministicSql.Models;
using HrAssistant.Features.DeterministicSql.Validation;

namespace HrAssistant.Features.DeterministicSql.Services;

internal sealed class SqlCompiler(SemanticModel model)
{
    public CompiledQuery Compile(AnalyticalQuery request)
    {
        var plan = new AnalyticalQueryValidator(model).Validate(request);
        return new SqliteQueryBuilder(model, plan).Compile();
    }
}
