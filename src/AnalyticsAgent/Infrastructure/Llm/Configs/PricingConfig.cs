namespace HrAssistant.Infrastructure.Llm.Configs;

internal sealed class PricingConfig
{
    public string? Unit { get; set; }
    public decimal? InputPerMillion { get; set; }
    public decimal? CachedInputPerMillion { get; set; }
    public decimal? OutputPerMillion { get; set; }
    public decimal? PerCall { get; set; }
    public decimal? LimitPerQuestion { get; set; }

    public void ApplyDefaults(LlmClientConfig client)
    {
        if (InputPerMillion.HasValue || OutputPerMillion.HasValue || CachedInputPerMillion.HasValue || PerCall.HasValue
            || !string.IsNullOrWhiteSpace(Unit) && Unit != "₽" && Unit != "RUB")
        {
            return;
        }

        if (client.BaseUrl is not { IsAbsoluteUri: true, Scheme: "https", Host: "ai.api.cloud.yandex.net" }
            || !Uri.TryCreate(client.Model, UriKind.Absolute, out var model)
            || model.Scheme != "gpt" || model.AbsolutePath.TrimEnd('/') != "/deepseek-v4.1-flash")
        {
            return;
        }

        // Синхронный тариф Yandex AI Studio, ₽ за миллион токенов. Источник в docs/engineering/answer-usage.md.
        if (string.IsNullOrWhiteSpace(Unit)) Unit = "₽";
        InputPerMillion = 300m;
        CachedInputPerMillion = 75m;
        OutputPerMillion = 500m;
    }

    public bool IsValid() =>
        InputPerMillion is not < 0 && OutputPerMillion is not < 0 && PerCall is not < 0
        && (!CachedInputPerMillion.HasValue || CachedInputPerMillion >= 0 && InputPerMillion.HasValue)
        && LimitPerQuestion is not < 0 && InputPerMillion.HasValue == OutputPerMillion.HasValue
        && (!InputPerMillion.HasValue && !PerCall.HasValue && !LimitPerQuestion.HasValue
            || !string.IsNullOrWhiteSpace(Unit) && Unit.Length <= 24 && (InputPerMillion.HasValue || PerCall.HasValue));
}
