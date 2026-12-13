using System.ComponentModel.DataAnnotations;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.Usage.DTOs.Responses;
using HrAssistant.Features.Usage.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.Usage.Controllers;

[ApiController]
[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/usage")]
public sealed class UsageController(ISender sender) : ControllerBase
{
    [HttpGet("dashboard")]
    [Authorize(Policy = IdentityPolicies.ViewUsage)]
    [ProducesResponseType<UsageDashboardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<UsageDashboardResponse> Dashboard(
        CancellationToken cancellationToken,
        [FromQuery, Range(1, 365, ErrorMessage = "Укажите период от 1 до 365 дней.")] int days = 30) =>
        sender.Send(new GetUsageDashboardQuery(days), cancellationToken);

    [HttpGet("me")]
    [ProducesResponseType<PersonalUsageResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PersonalUsageResponse>> Personal(
        CancellationToken cancellationToken,
        [FromQuery, StringLength(100)] string timeZone = "UTC")
    {
        if (!TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZone, out _)
            || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone))
        {
            ModelState.AddModelError(nameof(timeZone), "Укажите часовой пояс в формате IANA.");
            return ValidationProblem(ModelState);
        }

        return await sender.Send(new GetPersonalUsageQuery(zone), cancellationToken);
    }
}
