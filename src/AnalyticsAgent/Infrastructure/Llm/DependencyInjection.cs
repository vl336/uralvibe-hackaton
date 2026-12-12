using System.ClientModel;
using System.ClientModel.Primitives;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Telemetry;
using HrAssistant.Infrastructure.Llm.Configs;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using SdkOpenAIClient = OpenAI.OpenAIClient;

namespace HrAssistant.Infrastructure.Llm;

public static class DependencyInjection
{
    internal static IServiceCollection AddLlmClient(this IServiceCollection services, string sectionName)
    {
        services.AddOptions<LlmClientConfig>().BindConfiguration(sectionName);
        services.AddOptions<PricingConfig>().BindConfiguration($"{sectionName}:Pricing")
            .PostConfigure<IOptions<LlmClientConfig>>((prices, client) => prices.ApplyDefaults(client.Value))
            .Validate(config => config.IsValid(), "Проверьте единицу, тарифы и лимит AnalyticsAgent:Pricing.")
            .ValidateOnStart();
        services.AddScoped<AnswerUsage>();
        services.AddScoped<IAnswerUsage>(provider => provider.GetRequiredService<AnswerUsage>());
        services.TryAddSingleton(provider =>
        {
            var llmConfig = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
            var options = new OpenAIClientOptions();
            options.AddPolicy(new UsagePolicy(), PipelinePosition.PerTry);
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

        return services.AddScoped<ILlmClient>(provider =>
        {
            var llmConfig = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
            var model = GetAgentModel(llmConfig);
            return new LlmClient(GetChatClient(provider, model), model, llmConfig.MaxOutputTokens,
                provider.GetRequiredService<AgentTraceFactory>(), provider.GetRequiredService<AnswerUsage>());
        });
    }

    public static IServiceCollection AddJudgeClient(this IServiceCollection services)
    {
        services.AddOptions<JudgeConfig>().BindConfiguration("Evaluations");
        return services.AddSingleton<IJudgeClient>(provider =>
        {
            var config = provider.GetRequiredService<IOptions<JudgeConfig>>().Value;
            var model = string.IsNullOrWhiteSpace(config.JudgeModel)
                ? GetAgentModel(provider.GetRequiredService<IOptions<LlmClientConfig>>().Value)
                : config.JudgeModel.Trim();
            return new JudgeClient(GetChatClient(provider, model), model, TimeSpan.FromSeconds(config.JudgeTimeoutSeconds));
        });
    }

    private static string GetAgentModel(LlmClientConfig config) =>
        string.IsNullOrWhiteSpace(config.Model) ? "gpt-5.2" : config.Model.Trim();

    private static ChatClient? GetChatClient(IServiceProvider provider, string model)
    {
        var config = provider.GetRequiredService<IOptions<LlmClientConfig>>().Value;
        return string.IsNullOrWhiteSpace(config.OpenAIApiKey)
            ? null
            : provider.GetRequiredService<SdkOpenAIClient>().GetChatClient(model);
    }
}
