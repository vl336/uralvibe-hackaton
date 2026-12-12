namespace HrAssistant.Features.Common.Contracts;

public interface IJudgeClient
{
    string Model { get; }

    Task<JudgeVerdict> JudgeAsync(string instructions, string input, CancellationToken cancellationToken);
}

public sealed record JudgeVerdict(bool IntentMatches, bool MeaningMatches, string Reason, string[][] ObservedRows);
