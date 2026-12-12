
namespace HrAssistant.Infrastructure.Llm.Configs;

public sealed class LlmClientConfig
{
    public string OpenAIApiKey { get; set; } = string.Empty;

    public Uri? BaseUrl { get; set; }

    public string Model { get; set; } = "gpt-5.2";

    public int MaxOutputTokens { get; set; } = 8_000;
}
