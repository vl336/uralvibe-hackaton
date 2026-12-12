using HrAssistant.Features.Common.Contracts;
using HrAssistant.Infrastructure.Llm.Configs;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using SdkOpenAIClient = OpenAI.OpenAIClient;

namespace HrAssistant.Infrastructure.Llm;

internal static class DependencyInjection
{
    internal static IServiceCollection AddLlmClient(this IServiceCollection services, string sectionName)
    {
        services.AddOptions<LlmClientConfig>().BindConfiguration(sectionName);
        return services.AddSingleton<ILlmClient>(provider =>
        {
            var llmConfig = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
            var model = string.IsNullOrWhiteSpace(llmConfig.Model)
                ? "gpt-5.2"
                : llmConfig.Model.Trim();
            ChatClient? chatClient = string.IsNullOrWhiteSpace(llmConfig.OpenAIApiKey)
                ? null
                : new SdkOpenAIClient(llmConfig.OpenAIApiKey).GetChatClient(model);

            return new LlmClient(chatClient, model, llmConfig.MaxOutputTokens);
        });
    }
}
