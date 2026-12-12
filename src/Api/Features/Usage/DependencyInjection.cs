using HrAssistant.Features.Usage.Configs;
using HrAssistant.Features.Usage.Contracts;
using HrAssistant.Features.Usage.Repositories;
using HrAssistant.Features.Usage.Services;
using HrAssistant.Infrastructure.Llm;

namespace HrAssistant.Features.Usage;

internal static class DependencyInjection
{
    public static IServiceCollection AddUsage(this IServiceCollection services)
    {
        services.AddSingleton<IQuestionTopicClassifier, QuestionTopicClassifier>();
        services.AddScoped<UsageRepository>();
        services.AddOptions<UsageJudgeConfig>().BindConfiguration("Usage:Judge");
        services.AddJudgeClient();
        services.AddScoped<JudgmentRepository>();
        services.AddScoped<AnswerQualityService>();
        return services.AddHostedService<AnswerQualityWorker>();
    }
}
