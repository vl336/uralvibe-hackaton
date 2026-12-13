using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.Reports.Commands;
using HrAssistant.Features.Reports.DTOs.Requests;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HrAssistant.Features.Reports.Controllers;

[ApiController]
[Authorize(Policy = IdentityPolicies.Analytics)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[Route("api/reports")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
public sealed class ReportsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ReportListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReportListResponse>> List(
        [FromQuery] ListReportsRequest request, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new ListReportsQuery(request), cancellationToken));

    [HttpPut("{reportId}/favorite")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> AddFavorite(string reportId, CancellationToken cancellationToken) =>
        SetFavoriteAsync(reportId, true, cancellationToken);

    [HttpDelete("{reportId}/favorite")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> RemoveFavorite(string reportId, CancellationToken cancellationToken) =>
        SetFavoriteAsync(reportId, false, cancellationToken);

    [HttpPost]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportResponse>> Create(CreateReportRequest request, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var report = await sender.Send(new CreateReportCommand(request.Title, request.ResultId), cancellationToken);
            return report is null ? NotFound() : CreatedAtAction(nameof(Get), new { reportId = report.Id }, report);
        });

    [HttpGet("{reportId}")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportResponse>> Get(
        string reportId,
        [FromQuery] string? shareToken,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var report = await sender.Send(new GetReportQuery(reportId, shareToken), cancellationToken);
            return report is null ? NotFound() : Ok(report);
        });

    [HttpDelete("{reportId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult> Delete(string reportId, CancellationToken cancellationToken) =>
        ExecuteAsync(async () =>
        {
            await sender.Send(new DeleteReportCommand(reportId), cancellationToken);
            return NoContent();
        });

    [HttpPatch("{reportId}")]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReportResponse>> Update(
        string reportId,
        [FromBody] UpdateReportRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await sender.Send(new UpdateReportCommand(reportId, request), cancellationToken)));

    [HttpPost("{reportId}/refresh")]
    [ProducesResponseType<ReportSnapshotDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<ReportSnapshotDto>> RefreshSnapshot(
        string reportId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await sender.Send(new RefreshReportSnapshotCommand(reportId), cancellationToken)));

    [HttpGet("{reportId}/snapshots")]
    [ProducesResponseType<IReadOnlyList<ReportSnapshotDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ReportSnapshotDto>>> GetSnapshots(
        string reportId,
        [FromQuery] string? shareToken,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await sender.Send(new GetReportSnapshotsQuery(reportId, shareToken), cancellationToken)));

    [HttpGet("{reportId}/access")]
    [ProducesResponseType<IReadOnlyList<ReportAccessGrantDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ReportAccessGrantDto>>> GetAccess(
        string reportId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await sender.Send(new GetReportAccessQuery(reportId), cancellationToken)));

    [HttpPost("{reportId}/access")]
    [ProducesResponseType<ReportAccessGrantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportAccessGrantDto>> GrantAccess(
        string reportId,
        [FromBody] GrantReportAccessRequest request,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await sender.Send(
            new GrantReportAccessCommand(reportId, request.UserId, request.Permission),
            cancellationToken)));

    [HttpDelete("{reportId}/access/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeAccess(
        string reportId,
        string userId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await sender.Send(new RevokeReportAccessCommand(reportId, userId), cancellationToken);
            return NoContent();
        });

    [HttpGet("{reportId}/share-link")]
    [ProducesResponseType<ReportShareLinkDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportShareLinkDto>> GetShareLink(
        string reportId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            var link = await sender.Send(new GetReportShareLinkQuery(reportId), cancellationToken);
            return link is null ? NotFound() : Ok(link);
        });

    [HttpPost("{reportId}/share-link")]
    [ProducesResponseType<ReportShareLinkDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReportShareLinkDto>> CreateShareLink(
        string reportId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () => Ok(await sender.Send(new CreateReportShareLinkCommand(reportId), cancellationToken)));

    [HttpDelete("{reportId}/share-link")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeShareLink(
        string reportId,
        CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await sender.Send(new RevokeReportShareLinkCommand(reportId), cancellationToken);
            return NoContent();
        });

    [HttpPost("{reportId}/panels")]
    [ProducesResponseType<PanelResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PanelResponse>> AddPanel(
        string reportId, AddPanelRequest request, CancellationToken cancellationToken)
    {
        var command = new AddPanelCommand(reportId, request.ResultId, request.ChartId);
        var panel = await sender.Send(command, cancellationToken);
        return panel is null ? NotFound() : StatusCode(StatusCodes.Status201Created, panel);
    }

    [HttpPost("{reportId}/panels/{panelId}/refresh")]
    [ProducesResponseType<RefreshPanelResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<RefreshPanelResponse>> Refresh(
        string reportId, string panelId, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RefreshPanelQuery(reportId, panelId), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    private async Task<IActionResult> SetFavoriteAsync(string reportId, bool favorite, CancellationToken cancellationToken) =>
        await ExecuteAsync(async () =>
        {
            await sender.Send(new SetReportFavoriteCommand(reportId, favorite), cancellationToken);
            return NoContent();
        });

    private async Task<ActionResult> ExecuteAsync(Func<Task<ActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (ReportNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Отчёт не найден", Detail = ex.Message, Status = StatusCodes.Status404NotFound });
        }
        catch (ReportAccessDeniedException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Title = "Доступ запрещён", Detail = ex.Message, Status = StatusCodes.Status403Forbidden });
        }
        catch (ReportConcurrencyException ex)
        {
            return Conflict(new ProblemDetails { Title = "Конфликт версий", Detail = ex.Message, Status = StatusCodes.Status409Conflict });
        }
        catch (ReportDataUnavailableException ex)
        {
            return Conflict(new ProblemDetails { Title = "Нет данных для отчёта", Detail = ex.Message, Status = StatusCodes.Status409Conflict });
        }
        catch (ReportRefreshFailedException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new ProblemDetails { Title = "Ошибка обновления отчёта", Detail = ex.Message, Status = StatusCodes.Status502BadGateway });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Некорректный запрос", Detail = ex.Message, Status = StatusCodes.Status400BadRequest });
        }
    }
}
