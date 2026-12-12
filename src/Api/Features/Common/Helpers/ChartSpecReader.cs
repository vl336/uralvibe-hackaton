using System.Text.Json;
using HrAssistant.Api.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;

namespace HrAssistant.Api.Features.Common.Helpers;

internal static class ChartSpecReader
{
    public static ChartSpec Read(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<ChartSpec>(json, JsonSerializerOptions.Web)
                ?? throw new JsonException("Пустое описание графика.");
        }
        catch (JsonException exception)
        {
            throw new AgentException("Не удалось прочитать сохранённую конфигурацию графика.", 409, exception);
        }
    }
}
