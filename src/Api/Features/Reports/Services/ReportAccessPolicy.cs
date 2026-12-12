using System.Text.Json;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Api.Features.Common.Services;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Models;
using Microsoft.EntityFrameworkCore;

namespace HrAssistant.Features.Reports.Services;

internal interface IReportAccessPolicy
{
    Task<ReportAccessEvaluation> EvaluateAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanReadAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanEditAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanRefreshAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanManageAccessAsync(Report report, CancellationToken cancellationToken);
}

internal sealed class ReportAccessPolicy(
    ICurrentUserContext currentUser,
    HrAssistantDbContext dbContext) : IReportAccessPolicy
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> AllowedSyntheticSources = new(StringComparer.OrdinalIgnoreCase) { "hr", "hr-synthetic" };

    public async Task<ReportAccessEvaluation> EvaluateAsync(Report report, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var userRole = currentUser.Role;

        // Перепроверяем актуальный статус пользователя в БД.
        if (Guid.TryParse(userId, out var userGuid))
        {
            var account = await dbContext.UserAccounts
                .AsNoTracking()
                .Where(u => u.Id == userGuid)
                .Select(u => new { u.Status, u.Role })
                .FirstOrDefaultAsync(cancellationToken);

            if (account is null || !string.Equals(account.Status, "active", StringComparison.Ordinal))
            {
                return Denied();
            }

            userRole = account.Role;
        }

        if (!IsDataScopePermitted(report.DataScope, userRole))
        {
            return Denied();
        }

        var isOwner = string.Equals(report.OwnerId, userId, StringComparison.Ordinal);
        var isViewer = !isOwner && report.AccessGrants.Any(g =>
            string.Equals(g.UserId, userId, StringComparison.Ordinal)
            && string.Equals(g.Permission, "viewer", StringComparison.Ordinal));

        var isLegacy = report.OwnerId == LocalWorkspace.LegacyOwnerId;
        var canRead = isOwner || isViewer || isLegacy;
        var canEdit = isOwner || isLegacy;
        var canRefresh = isOwner;
        var canShare = isOwner;
        var canViewSql = canRead && currentUser.CanViewSql;

        return new ReportAccessEvaluation(
            canRead,
            new ReportCapabilitiesDto(canEdit, canRefresh, canShare, canViewSql));
    }

    public async Task<ReportAccessEvaluation> EnsureCanReadAsync(Report report, CancellationToken cancellationToken)
    {
        var eval = await EvaluateAsync(report, cancellationToken);
        if (!eval.CanRead)
        {
            throw new ReportAccessDeniedException(report.Id);
        }

        return eval;
    }

    public async Task<ReportAccessEvaluation> EnsureCanEditAsync(Report report, CancellationToken cancellationToken)
    {
        var eval = await EvaluateAsync(report, cancellationToken);
        if (!eval.Capabilities.CanEdit)
        {
            throw new ReportAccessDeniedException(report.Id);
        }

        return eval;
    }

    public async Task<ReportAccessEvaluation> EnsureCanRefreshAsync(Report report, CancellationToken cancellationToken)
    {
        var eval = await EvaluateAsync(report, cancellationToken);
        if (!eval.Capabilities.CanRefresh)
        {
            throw new ReportAccessDeniedException(report.Id);
        }

        return eval;
    }

    public async Task<ReportAccessEvaluation> EnsureCanManageAccessAsync(Report report, CancellationToken cancellationToken)
    {
        var eval = await EvaluateAsync(report, cancellationToken);
        if (!eval.Capabilities.CanShare)
        {
            throw new ReportAccessDeniedException(report.Id);
        }

        return eval;
    }

    private static bool IsDataScopePermitted(string? dataScopeJson, string userRole)
    {
        if (string.IsNullOrWhiteSpace(dataScopeJson))
        {
            return AccessRoleCatalog.RoleCodes.Contains(userRole, StringComparer.Ordinal);
        }

        ReportDataScope? scope;
        try
        {
            scope = JsonSerializer.Deserialize<ReportDataScope>(dataScopeJson, JsonOptions);
        }
        catch (JsonException)
        {
            return false;
        }

        if (scope is null || scope.Classification != "synthetic" || !AllowedSyntheticSources.Contains(scope.SourceId))
        {
            return false;
        }

        if (scope.AllowedRoles is { Count: > 0 } allowedRoles)
        {
            return allowedRoles.Contains(userRole, StringComparer.OrdinalIgnoreCase);
        }

        return AccessRoleCatalog.RoleCodes.Contains(userRole, StringComparer.Ordinal);
    }

    private static ReportAccessEvaluation Denied() =>
        new(false, new ReportCapabilitiesDto(false, false, false, false));
}

internal sealed record ReportAccessEvaluation(
    bool CanRead,
    ReportCapabilitiesDto Capabilities);
