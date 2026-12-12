using System.ComponentModel.DataAnnotations;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.Usage.DTOs.Responses;
using HrAssistant.Features.Usage.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.Usage.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.ViewUsage)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/usage")]
public sealed class UsageController(ISender sender) : ControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType<UsageDashboardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public Task<UsageDashboardResponse> Dashboard(
        CancellationToken cancellationToken,
        [FromQuery, Range(1, 365, ErrorMessage = "Укажите период от 1 до 365 дней.")] int days = 30) =>
        sender.Send(new GetUsageDashboardQuery(days), cancellationToken);
}
