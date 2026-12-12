using HrAssistant.Features.Usage.DTOs.Responses;
using HrAssistant.Features.Usage.Models;

namespace HrAssistant.Features.Usage.Helpers;

internal static class UsageSummary
{
    public static UsageDashboardResponse Build(
        IReadOnlyList<UsageSample> samples, int days, DateTimeOffset from, DateTimeOffset to)
    {
        var completed = samples.Where(sample => sample.Status == "completed").ToList();
        var priced = samples.Where(sample => sample.Cost.HasValue && !string.IsNullOrWhiteSpace(sample.CostUnit)).ToList();
        var units = priced.Select(sample => sample.CostUnit).Distinct().ToList();
        var topics = samples.GroupBy(sample => sample.Topic ?? "Без категории")
            .Select(group => new UsageTopic(group.Key, group.Count()))
            .OrderByDescending(item => item.Questions).ThenBy(item => item.Topic, StringComparer.Ordinal).ToArray();

        return new UsageDashboardResponse(
            days, from, to, samples.Count, completed.Count,
            samples.Count(sample => sample.Status == "needs_clarification"),
            samples.Count(sample => sample.Status == "failed"),
            samples.Count(sample => sample.Status == "cancelled"),
            samples.Count(sample => sample.Status == "running"),
            samples.Count(sample => sample.CacheHit),
            samples.Sum(sample => (long)(sample.LlmCalls ?? 0)),
            samples.Sum(sample => (long)sample.JudgeCalls),
            samples.Sum(sample => (long)(sample.InputTokens ?? 0)),
            samples.Sum(sample => (long)(sample.OutputTokens ?? 0)),
            units.Count == 1 ? priced.Sum(sample => sample.Cost) : null,
            units.Count == 1 ? units[0] : null, priced.Count,
            new UsageLatency(Latency(completed), Latency(completed.Where(sample => sample.Typical))),
            Quality(completed), topics);
    }

    private static UsageQuality Quality(IReadOnlyList<UsageSample> completed)
    {
        var correct = completed.Count(sample => sample.IsCorrect == true);
        var incorrect = completed.Count(sample => sample.IsCorrect == false);
        var evaluated = correct + incorrect;
        var failed = completed.Count(sample => sample.IsCorrect is null && sample.JudgmentFailed);
        var pending = completed.Count(sample =>
            sample.Topic is not null && sample.IsCorrect is null && !sample.JudgmentFailed);

        return new UsageQuality(
            completed.Count, evaluated, correct, incorrect, pending, failed,
            evaluated == 0 ? null : (double)correct / evaluated,
            completed.Count == 0 ? null : (double)evaluated / completed.Count);
    }

    private static UsagePercentiles Latency(IEnumerable<UsageSample> samples)
    {
        var durations = samples.Select(sample => sample.DurationMs).OfType<long>().Order().ToArray();
        return new UsagePercentiles(durations.Length, Percentile(durations, 0.50), Percentile(durations, 0.95));
    }

    private static double? Percentile(long[] sorted, double fraction)
    {
        if (sorted.Length == 0)
        {
            return null;
        }

        var rank = fraction * (sorted.Length - 1);
        var left = (int)rank;
        var right = (int)Math.Ceiling(rank);
        return sorted[left] + (sorted[right] - sorted[left]) * (rank - left);
    }
}
