namespace HrAssistant.Infrastructure.Llm.Configs;

internal sealed class PricingConfig
{
    public string? Unit { get; set; }
    public decimal? InputPerMillion { get; set; }
    public decimal? OutputPerMillion { get; set; }
    public decimal? PerCall { get; set; }
    public decimal? LimitPerQuestion { get; set; }

    public bool IsValid() =>
        InputPerMillion is not < 0 && OutputPerMillion is not < 0 && PerCall is not < 0
        && LimitPerQuestion is not < 0 && InputPerMillion.HasValue == OutputPerMillion.HasValue
        && (!InputPerMillion.HasValue && !PerCall.HasValue && !LimitPerQuestion.HasValue
            || !string.IsNullOrWhiteSpace(Unit) && Unit.Length <= 24 && (InputPerMillion.HasValue || PerCall.HasValue));
}
