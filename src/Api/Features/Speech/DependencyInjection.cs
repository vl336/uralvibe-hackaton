using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.Services;
using Microsoft.Extensions.Configuration;

namespace HrAssistant.Features.Speech;

internal static class DependencyInjection
{
    internal static IServiceCollection AddSpeech(this IServiceCollection services)
    {
        services.AddOptions<SpeechConfig>()
            .BindConfiguration("Speech")
            .Configure<IConfiguration>((config, configuration) =>
            {
                if (string.IsNullOrWhiteSpace(config.ApiKey) && string.IsNullOrWhiteSpace(config.IamToken))
                {
                    config.ApiKey = configuration["AnalyticsAgent:OpenAIApiKey"] ?? string.Empty;
                }
            });
        services.AddHttpClient<YandexSpeechKitClient>();
        services.AddScoped<ISpeechStreamingClient, YandexSpeechStreamingClient>();
        services.AddScoped<SpeechWebSocketHandler>();
        return services;
    }
}
