using HrAssistant.Features.Common.Contracts;
using HrAssistant.Infrastructure.Llm.Configs;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using SdkOpenAIClient = OpenAI.OpenAIClient;

namespace HrAssistant.Infrastructure.Llm;

internal static class DependencyInjection
{
    internal static IServiceCollection AddLlmClient(this IServiceCollection services, string sectionName)
    {
        services.AddOptions<LlmClientConfig>().BindConfiguration(sectionName);
        services.AddOptions<JudgeConfig>().BindConfiguration("Evaluations");
        services.TryAddSingleton(provider =>
        {
            var llmConfig = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
            return new SdkOpenAIClient(llmConfig.OpenAIApiKey);
        });

        services.AddSingleton<ILlmClient>(provider =>
        {
            var llmConfig = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
            var model = string.IsNullOrWhiteSpace(llmConfig.Model)
                ? "gpt-5.2"
                : llmConfig.Model.Trim();
            return new LlmClient(GetChatClient(provider, model), model, llmConfig.MaxOutputTokens);
        });

        return services.AddSingleton<IJudgeClient>(provider =>
        {
            var judgeModel = provider.GetRequiredService<IOptions<JudgeConfig>>().Value.JudgeModel;
            var model = string.IsNullOrWhiteSpace(judgeModel)
                ? provider.GetRequiredService<ILlmClient>().Model
                : judgeModel.Trim();
            return new JudgeClient(GetChatClient(provider, model), model);
        });
    }

    private static ChatClient? GetChatClient(IServiceProvider provider, string model)
    {
        var config = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
        return string.IsNullOrWhiteSpace(config.OpenAIApiKey)
            ? null
            : provider.GetRequiredService<SdkOpenAIClient>().GetChatClient(model);
    }
}
