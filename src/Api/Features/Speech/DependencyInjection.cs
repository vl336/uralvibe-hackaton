using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.Services;

namespace HrAssistant.Features.Speech;

internal static class DependencyInjection
{
    internal static IServiceCollection AddSpeech(this IServiceCollection services)
    {
        services.AddOptions<SpeechConfig>()
            .BindConfiguration("Speech");
        services.AddHttpClient<YandexSpeechKitClient>();
        services.AddScoped<ISpeechStreamingClient, YandexSpeechStreamingClient>();
        services.AddScoped<SpeechWebSocketHandler>();
        return services;
    }
}
