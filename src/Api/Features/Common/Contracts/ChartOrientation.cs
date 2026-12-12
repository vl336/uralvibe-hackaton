using System.Text.Json.Serialization;
using HrAssistant.Api.Features.Common.Helpers;

namespace HrAssistant.Api.Features.Common.Contracts;

[JsonConverter(typeof(ChartEnumConverter<ChartOrientation>))]
public enum ChartOrientation
{
    Horizontal,
    Vertical
}
