using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Common.Contracts;

namespace HrAssistant.Features.AnalyticsAgent.Models;

internal sealed record ChartBlock(string DataSetId, ChartSpec ChartSpec);

internal sealed record BoundChart(ChartSpec ChartSpec, QueryDataSet DataSet);

internal sealed record FormattedAnswer(string Answer, IReadOnlyList<BoundChart> Charts);
