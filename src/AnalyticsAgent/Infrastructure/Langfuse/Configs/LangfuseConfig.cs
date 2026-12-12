namespace HrAssistant.Infrastructure.Langfuse.Configs;

public sealed class LangfuseConfig
{
    public bool UseLite { get; set; }

    public string BaseUrl { get; set; } = "http://localhost:3000";

    public string ProjectId { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;

    public bool CaptureToolPayloads { get; set; }

    public bool CaptureModelPayloads { get; set; }
}
