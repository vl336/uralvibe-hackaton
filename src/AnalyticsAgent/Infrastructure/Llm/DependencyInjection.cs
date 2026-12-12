using System.ClientModel;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Telemetry;
using HrAssistant.Infrastructure.Llm.Configs;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using SdkOpenAIClient = OpenAI.OpenAIClient;

namespace HrAssistant.Infrastructure.Llm;

internal static class DependencyInjection
{
    internal static IServiceCollection AddLlmClient(this IServiceCollection services, string sectionName)
    {
        services.AddOptions<LlmClientConfig>().BindConfiguration(sectionName);
        services.TryAddSingleton(provider =>
        {
            var llmConfig = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
            var options = new OpenAIClientOptions();
            if (llmConfig.BaseUrl is { } endpoint)
            {
                options.Endpoint = endpoint;
                if (Uri.TryCreate(llmConfig.Model, UriKind.Absolute, out var model) && model.Scheme == "gpt")
                {
                    options.ProjectId = model.Host;
                }
            }

            return new SdkOpenAIClient(new ApiKeyCredential(llmConfig.OpenAIApiKey), options);
        });

        return services.AddSingleton<ILlmClient>(provider =>
        {
            var llmConfig = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
            var model = string.IsNullOrWhiteSpace(llmConfig.Model)
                ? "gpt-5.2"
                : llmConfig.Model.Trim();
            return new LlmClient(GetChatClient(provider, model), model, llmConfig.MaxOutputTokens,
                provider.GetRequiredService<AgentTraceFactory>());
        });
    }

    internal static IServiceCollection AddJudgeClient(this IServiceCollection services)
    {
        services.AddOptions<JudgeConfig>().BindConfiguration("Evaluations");
        return services.AddSingleton<IJudgeClient>(provider =>
        {
            var config = provider.GetRequiredService<IOptions<JudgeConfig>>().Value;
            var model = string.IsNullOrWhiteSpace(config.JudgeModel)
                ? provider.GetRequiredService<ILlmClient>().Model
                : config.JudgeModel.Trim();
            return new JudgeClient(GetChatClient(provider, model), model, TimeSpan.FromSeconds(config.JudgeTimeoutSeconds));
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
