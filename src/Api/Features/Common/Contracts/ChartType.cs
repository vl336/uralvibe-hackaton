using System.Text.Json.Serialization;
using HrAssistant.Api.Features.Common.Helpers;

namespace HrAssistant.Api.Features.Common.Contracts;

[JsonConverter(typeof(ChartEnumConverter<ChartType>))]
public enum ChartType
{
    Bar,
    Line,
    Area,
    Donut
}
