using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.Speech.Commands;
using HrAssistant.Features.Speech.Configs;
using HrAssistant.Features.Speech.DTOs.Responses;
using HrAssistant.Features.Speech.Exceptions;
using HrAssistant.Features.Speech.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HrAssistant.Features.Speech.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/speech")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class SpeechController(
    ISender sender,
    IOptions<SpeechConfig> options,
    SpeechWebSocketHandler webSocketHandler) : ControllerBase
{
    [HttpGet("stream")]
    [ProducesResponseType(StatusCodes.Status101SwitchingProtocols)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task Stream(CancellationToken cancellationToken)
    {
        if (!HttpContext.WebSockets.IsWebSocketRequest)
        {
            HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        using var webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
        await webSocketHandler.HandleAsync(webSocket, cancellationToken);
    }

    [HttpPost("recognize")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    [ProducesResponseType<RecognizeSpeechResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<RecognizeSpeechResponse>> Recognize(
        IFormFile? audio,
        CancellationToken cancellationToken)
    {
        if (audio is null || audio.Length == 0)
        {
            return Problem(detail: "Не передан аудиофайл для распознавания.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (audio.Length > options.Value.MaxAudioBytes)
        {
            return Problem(detail: "Размер аудиофайла превышает допустимый предел.", statusCode: StatusCodes.Status400BadRequest);
        }

        await using var buffer = new MemoryStream((int)audio.Length);
        await audio.CopyToAsync(buffer, cancellationToken);

        try
        {
            var text = await sender.Send(new RecognizeSpeechCommand(buffer.ToArray()), cancellationToken);
            return Ok(new RecognizeSpeechResponse(text));
        }
        catch (SpeechRecognitionException ex)
        {
            return Problem(detail: ex.Message, statusCode: ex.StatusCode);
        }
    }
}
