using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Infrastructure.Llm.Configs;
using Microsoft.Extensions.Options;

namespace HrAssistant.Infrastructure.Llm;

internal sealed class AnswerUsage(IOptions<PricingConfig> options) : IAnswerUsage
{
    private readonly PricingConfig prices = options.Value;
    private int calls;
    private int measured;
    private int input;
    private int output;

    public void Reset() => calls = measured = input = output = 0;

    public void StartCall()
    {
        if (prices.LimitPerQuestion is { } limit)
        {
            var spent = Cost();
            if (spent is null || spent >= limit || spent + prices.PerCall.GetValueOrDefault() > limit)
            {
                throw new AgentException("Нельзя продолжить генерацию в пределах бюджета вопроса.", 429);
            }
        }
        calls++;
    }

    public void RecordTokens(int inputTokens, int outputTokens)
    {
        measured++;
        input += inputTokens;
        output += outputTokens;
    }

    public ModelUsage Snapshot() => new(
        calls, measured == calls ? input : null, measured == calls ? output : null,
        Cost(), prices.Unit?.Trim(), prices.LimitPerQuestion);

    private decimal? Cost()
    {
        if (calls == 0) return 0;
        var fixedCost = prices.PerCall * calls;
        if (!prices.InputPerMillion.HasValue) return fixedCost;

        // Не выдаём неполную сумму за стоимость всех раундов.
        if (measured != calls) return null;
        return fixedCost.GetValueOrDefault()
            + (input * prices.InputPerMillion + output * prices.OutputPerMillion) / 1_000_000m;
    }
}
