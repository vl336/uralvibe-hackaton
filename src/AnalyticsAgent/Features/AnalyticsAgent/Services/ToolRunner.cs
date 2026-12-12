using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using HrAssistant.Features.AnalyticsAgent.Models;
using HrAssistant.Features.Common.Telemetry;
using OpenAI.Chat;

namespace HrAssistant.Features.AnalyticsAgent.Services;

internal sealed class ToolRunner(ToolRegistry registry, bool capturePayloads)
{
    private static readonly JsonSerializerOptions ToolJson = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic, UnicodeRanges.GeneralPunctuation)
    };

    public async Task<ToolRunResult> RunAsync(
        ChatToolCall call,
        ToolExecutionContext context,
        ActivityContext traceContext,
        CancellationToken cancellationToken)
    {
        var tool = registry.Find(call.FunctionName);
        var toolName = tool?.Function.Name ?? "unknown_tool";
        using var trace = AgentTrace.Start(toolName, "tool", traceContext, cancellationToken);
        if (capturePayloads)
        {
            trace?.SetTag("langfuse.observation.input", call.FunctionArguments.ToString());
        }

        var result = await InvokeAsync(tool, call, context, cancellationToken);
        var payload = JsonSerializer.Serialize(result.Payload, ToolJson);
        if (capturePayloads)
        {
            trace?.SetTag("langfuse.observation.output", result.Clarification ?? payload);
        }

        var message = ChatMessage.CreateToolMessage(call.Id, payload);
        trace?.Complete(result.Succeeded);
        return new ToolRunResult(message, result.DataSet, result.Clarification, result.Succeeded);
    }

    private async ValueTask<ToolExecutionResult> InvokeAsync(
        RegisteredTool? tool,
        ChatToolCall call,
        ToolExecutionContext context,
        CancellationToken cancellationToken)
    {
        if (tool is null)
        {
            return ToolExecutionResult.Failure("Неизвестный инструмент. Используйте один из доступных инструментов.");
        }

        try
        {
            var values = JsonSerializer.Deserialize<Dictionary<string, object?>>(call.FunctionArguments.ToMemory().Span);
            if (values is null)
            {
                return ToolExecutionResult.Failure("Передайте аргументы инструмента в виде JSON-объекта.");
            }

            var arguments = new Microsoft.Extensions.AI.AIFunctionArguments(values)
            {
                Context = new Dictionary<object, object?> { [typeof(ToolExecutionContext)] = context }
            };
            var result = await tool.Function.InvokeAsync(arguments, cancellationToken);
            return result is ToolExecutionResult toolResult ? toolResult : new ToolExecutionResult(result);
        }
        catch (Exception exception) when (exception is JsonException or InvalidCastException
            or ArgumentException { ParamName: "arguments" })
        {
            return ToolExecutionResult.Failure("Аргументы вызова не соответствуют параметрам инструмента.");
        }
    }
}
