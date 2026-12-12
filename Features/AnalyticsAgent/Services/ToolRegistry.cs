using HrAssistant.Features.AnalyticsAgent.Models;
using Microsoft.Extensions.AI;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class ToolRegistry
{
    private readonly Dictionary<string, RegisteredTool> toolsByName = new(StringComparer.Ordinal);

    public void Register(string toolName, string toolDescription, Delegate handler)
    {
        var function = AIFunctionFactory.Create(handler, new AIFunctionFactoryOptions
        {
            Name = toolName,
            Description = toolDescription,
            ExcludeResultSchema = true,
            MarshalResult = static (result, _, _) => ValueTask.FromResult(result),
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
        if (!toolsByName.TryAdd(toolName, new RegisteredTool(function, definition)))
        {
            throw new InvalidOperationException($"Имя инструмента {toolName} уже зарегистрировано.");
        }
    }

    public IReadOnlyList<ChatTool> GetDefinitions() =>
        toolsByName.Values
            .Select(tool => tool.Definition)
            .ToArray();

    public RegisteredTool? Find(string toolName) => toolsByName.GetValueOrDefault(toolName);
}
