using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Infrastructure.Llm.Configs;
using Microsoft.Extensions.Options;
using OpenAI.Chat;

namespace HrAssistant.Infrastructure.Llm;

internal sealed class AnswerUsage(IOptions<PricingConfig> options) : IAnswerUsage
{
    private readonly PricingConfig prices = options.Value;
    private int calls;
    private int measured;
    private int input;
    private int cachedInput;
    private int output;
    private bool ChargesForTokens =>
        prices.InputPerMillion > 0m || prices.CachedInputPerMillion > 0m || prices.OutputPerMillion > 0m;

    public void Reset() => calls = measured = input = cachedInput = output = 0;

    public void StartCall()
    {
        if (prices.LimitPerQuestion is { } limit && (ChargesForTokens || prices.PerCall > 0m))
        {
            var spent = Cost();
            if (spent is null || spent >= limit || spent + prices.PerCall.GetValueOrDefault() > limit)
            {
                throw new AgentException("Нельзя продолжить генерацию в пределах бюджета вопроса.", 429);
            }
        }
        calls++;
    }

    public void RecordTokens(ChatTokenUsage current, ChatTokenUsage? previous)
    {
        // Сводки одного потока накопительные. Следующая заменяет предыдущую.
        if (previous is null)
        {
            measured++;
        }
        input += current.InputTokenCount - (previous?.InputTokenCount ?? 0);
        cachedInput += CachedTokens(current) - CachedTokens(previous);
        output += current.OutputTokenCount - (previous?.OutputTokenCount ?? 0);
    }

    internal static int CachedTokens(ChatTokenUsage? usage) =>
        usage?.InputTokenDetails?.CachedTokenCount is int cached && cached >= 0 && cached <= usage.InputTokenCount
            ? cached : 0;

    public ModelUsage Snapshot() => new(
        calls, measured == calls ? input : null, measured == calls ? output : null,
        Cost(), prices.Unit?.Trim(), prices.LimitPerQuestion);

    private decimal? Cost()
    {
        if (calls == 0) return 0;
        var fixedCost = prices.PerCall * calls;
        if (!prices.InputPerMillion.HasValue) return fixedCost;
        if (!ChargesForTokens) return fixedCost.GetValueOrDefault();

        // Не выдаём неполную сумму за стоимость всех раундов.
        if (measured != calls) return null;
        var cachedRate = prices.CachedInputPerMillion ?? prices.InputPerMillion;
        var inputCost = (input - cachedInput) * prices.InputPerMillion + cachedInput * cachedRate;
        return fixedCost.GetValueOrDefault() + (inputCost + output * prices.OutputPerMillion) / 1_000_000m;
    }
}
