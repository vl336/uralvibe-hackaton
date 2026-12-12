using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Evaluations.Services;
using HrAssistant.Infrastructure.Llm;

namespace HrAssistant.Features.Evaluations;

public static class DependencyInjection
{
    public static IServiceCollection AddTypicalQuestions(this IServiceCollection services) =>
        services.AddSingleton<ITypicalQuestions, EvaluationSuite>();

    public static IServiceCollection AddEvaluations(this IServiceCollection services)
    {
        services.AddJudgeClient();
        services.AddSingleton<IAnalyticsAccessProvider, EvaluationAccessProvider>();
        services.AddSingleton<EvaluationSuite>();
        services.AddSingleton<AnswerJudge>();
        return services.AddScoped<IEvaluationRunner, EvaluationRunner>();
    }
}
