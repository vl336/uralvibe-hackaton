using HrAssistant.Features.Usage.Contracts;
using HrAssistant.Features.Usage.Repositories;
using HrAssistant.Features.Usage.Services;

namespace HrAssistant.Features.Usage;

internal static class DependencyInjection
{
    public static IServiceCollection AddUsage(this IServiceCollection services)
    {
        services.AddSingleton<IQuestionTopicClassifier, QuestionTopicClassifier>();
        return services.AddScoped<UsageRepository>();
    }
}
