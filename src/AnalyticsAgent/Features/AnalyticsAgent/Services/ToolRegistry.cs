using HrAssistant.Features.AnalyticsAgent.Models;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class ToolRegistry
{
    private readonly Dictionary<string, RegisteredTool> toolsByName = new(StringComparer.Ordinal);

    public void Register(string toolName, string toolDescription, Delegate handler, bool catalogDetails = false)
    {
        var function = AIFunctionFactory.Create(handler, new AIFunctionFactoryOptions
        {
            Name = toolName,
            Description = toolDescription,
            ExcludeResultSchema = true,
            MarshalResult = static (result, _, _) => ValueTask.FromResult(result),
            ConfigureParameterBinding = static parameter => parameter.ParameterType == typeof(ToolExecutionContext)
                ? new()
                {
                    ExcludeFromSchema = true,
                    BindParameter = static (_, arguments) => arguments.Context?[typeof(ToolExecutionContext)]
                        ?? throw new InvalidOperationException("Не задан контекст вызова инструмента.")
                }
                : default,
            JsonSchemaCreateOptions = new()
            {
                TransformOptions = new()
                {
                    DisallowAdditionalProperties = true,
                    RequireAllProperties = true
                }
            }
        });

        var definition = ChatTool.CreateFunctionTool(
            function.Name,
            function.Description,
            BinaryData.FromString(function.JsonSchema.GetRawText()),
            functionSchemaIsStrict: true);
        if (!toolsByName.TryAdd(toolName, new RegisteredTool(function, definition, catalogDetails)))
        {
            throw new InvalidOperationException($"Имя инструмента {toolName} уже зарегистрировано.");
        }
    }

    public IReadOnlyList<ChatTool> GetDefinitions(ToolExecutionContext context, bool includeCatalogDetails) =>
        toolsByName.Values
            .Where(tool => tool.IsAvailable(context) && (includeCatalogDetails || !tool.CatalogDetails))
            .Select(tool => tool.Definition)
            .ToArray();

    public RegisteredTool? Find(string toolName, ToolExecutionContext context) =>
        toolsByName.TryGetValue(toolName, out var tool) && tool.IsAvailable(context)
            ? tool : null;
}
