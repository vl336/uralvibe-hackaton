using HrAssistant.Features.AnalyticsAgent;
using HrAssistant.Infrastructure.Llm;
using HrAssistant.Infrastructure.Llm.Configs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using Xunit;

namespace Api.Tests;

public sealed class PricingTests
{
    private const string Endpoint = "https://ai.api.cloud.yandex.net/v1";
    private const string Model = "gpt://example/deepseek-v4.1-flash";

    [Fact]
    public void YandexFlashPricesUncachedCachedAndOutputTokensSeparately()
    {
        using var services = Services(limit: "0.26");
        using var scope = services.CreateScope();
        var meter = scope.ServiceProvider.GetRequiredService<AnswerUsage>();
        meter.StartCall();
        var first = Tokens(500, 300, 30);
        meter.RecordTokens(first, null);
        meter.RecordTokens(Tokens(1000, 400, 100), first);

        var usage = meter.Snapshot();
        Assert.Equal(1000, usage.InputTokens);
        Assert.Equal(100, usage.OutputTokens);
        Assert.Equal(0.26m, usage.Cost);
        Assert.Equal("₽", usage.CostUnit);
        Assert.True(usage.WithinBudget);

        meter.Reset();
        meter.StartCall();
        meter.RecordTokens(Tokens(1000, null, 0), null);
        Assert.Equal(0.30m, meter.Snapshot().Cost);
        Assert.False(meter.Snapshot().WithinBudget);
    }

    [Theory]
    [InlineData("https://example.org/v1", Model)]
    [InlineData(Endpoint, "gpt://example/other")]
    public void UnrelatedModelsHaveNoImplicitPrice(string url, string model)
    {
        using var services = Services(url, model);
        using var scope = services.CreateScope();
        var meter = scope.ServiceProvider.GetRequiredService<AnswerUsage>();
        meter.StartCall();
        meter.RecordTokens(Tokens(1000, 100, 100), null);
        Assert.Null(meter.Snapshot().Cost);
    }

    [Fact]
    public void ExplicitPricingOverridesTheWholeYandexTariff()
    {
        using var services = Services(unit: "test", input: "2", output: "3", flat: "0.1");
        using var scope = services.CreateScope();
        var meter = scope.ServiceProvider.GetRequiredService<AnswerUsage>();
        meter.StartCall();
        meter.RecordTokens(Tokens(1000, 400, 100), null);
        Assert.Equal(0.1023m, meter.Snapshot().Cost);
        Assert.Equal("test", meter.Snapshot().CostUnit);
    }

    [Fact]
    public void CachedInputPriceRequiresACompleteNonNegativeTariff()
    {
        using var incomplete = Services(unit: "₽", cached: "10");
        using var negative = Services(unit: "₽", input: "1", cached: "-1", output: "2");
        Assert.Throws<OptionsValidationException>(() => incomplete.GetRequiredService<IOptions<PricingConfig>>().Value);
        Assert.Throws<OptionsValidationException>(() => negative.GetRequiredService<IOptions<PricingConfig>>().Value);
    }

    private static ChatTokenUsage Tokens(int input, int? cached, int output) =>
        OpenAIChatModelFactory.ChatTokenUsage(inputTokenCount: input, outputTokenCount: output,
            totalTokenCount: input + output, inputTokenDetails: cached is int hits
                ? OpenAIChatModelFactory.ChatInputTokenUsageDetails(cachedTokenCount: hits) : null);

    private static ServiceProvider Services(string url = Endpoint, string model = Model,
        string unit = "", string input = "", string cached = "", string output = "", string flat = "", string limit = "")
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AnalyticsAgent:BaseUrl"] = url,
            ["AnalyticsAgent:Model"] = model,
            ["AnalyticsAgent:Pricing:Unit"] = unit,
            ["AnalyticsAgent:Pricing:InputPerMillion"] = input,
            ["AnalyticsAgent:Pricing:CachedInputPerMillion"] = cached,
            ["AnalyticsAgent:Pricing:OutputPerMillion"] = output,
            ["AnalyticsAgent:Pricing:PerCall"] = flat,
            ["AnalyticsAgent:Pricing:LimitPerQuestion"] = limit
        }).Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(config);
        services.AddLogging();
        services.AddAnalyticsAgent("AnalyticsAgent", "Langfuse");
        return services.BuildServiceProvider(validateScopes: true);
    }
}
