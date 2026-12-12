namespace HrAssistant.Features.Speech.Configs;

public sealed class SpeechConfig
{
    public string Endpoint { get; set; } = "https://stt.api.cloud.yandex.net/speech/v1/stt:recognize";
    public string ApiKey { get; set; } = string.Empty;
    public string IamToken { get; set; } = string.Empty;
    public string FolderId { get; set; } = string.Empty;
    public string Language { get; set; } = "ru-RU";
    public int SampleRateHertz { get; set; } = 16_000;
    public int MaxAudioBytes { get; set; } = 1024 * 1024;
    public int TimeoutSeconds { get; set; } = 30;
}
