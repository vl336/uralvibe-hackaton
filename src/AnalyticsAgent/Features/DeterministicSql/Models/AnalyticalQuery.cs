using System.Text.Json;
using System.Text.Json.Serialization;

namespace HrAssistant.Features.DeterministicSql.Models;

internal sealed record AnalyticalQuery(
    string[] Metrics,
    QueryTime Time,
    string[]? Dimensions = null,
    QueryFilter[]? Filters = null,
    QueryOrder[]? OrderBy = null,
    int? Limit = null,
    OrganizationScope? Scope = null)
{
    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };
}

internal sealed record QueryTime(TimeMode Mode, DateOnly? From = null, DateOnly? To = null);
internal sealed record QueryFilter(string Dimension, FilterOperator Operator, JsonElement[] Values);
internal sealed record QueryOrder(string Field, SortDirection Direction);
internal enum TimeMode { LatestSnapshot, OnDate, Monthly, Period }
internal enum FilterOperator { Eq, In }
internal enum SortDirection { Asc, Desc }
internal enum OrganizationScope { Company, Filtered }
