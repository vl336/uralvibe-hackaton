namespace HrAssistant.Features.Usage.Models;

internal sealed record PersonalUsageSample(DateTimeOffset StartedAt, long Tokens);
