using System.Text.Json;
using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.IdentityAccess.Constants;
using HrAssistant.Features.Reports.DTOs.Responses;
using HrAssistant.Features.Reports.Exceptions;
using HrAssistant.Features.Reports.Models;

namespace HrAssistant.Features.Reports.Services;

internal interface IReportAccessPolicy
{
    Task<bool> IsScopePermittedAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EvaluateAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanReadAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanEditAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanRefreshAsync(Report report, CancellationToken cancellationToken);
    Task<ReportAccessEvaluation> EnsureCanManageAccessAsync(Report report, CancellationToken cancellationToken);
}

internal sealed class ReportAccessPolicy(
    ICurrentUserContext currentUser,
    IAnalyticsAccessProvider accessProvider) : IReportAccessPolicy
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> AllowedSyntheticSources = new(StringComparer.OrdinalIgnoreCase) { "hr", "hr-synthetic" };

    public async Task<bool> IsScopePermittedAsync(Report report, CancellationToken cancellationToken)
    {
        var access = await accessProvider.GetAsync(cancellationToken);
        return access.IsAllowed
            && report.AccessScope == access.ScopeKey
            && IsDataScopePermitted(report.DataScope, currentUser.Role);
    }

    public async Task<ReportAccessEvaluation> EvaluateAsync(Report report, CancellationToken cancellationToken)
    {
        var access = await accessProvider.GetAsync(cancellationToken);
        if (!access.IsAllowed || report.AccessScope != access.ScopeKey
            || !IsDataScopePermitted(report.DataScope, currentUser.Role))
        {
            return Denied();
        }

        var userId = currentUser.UserId;
        var isOwner = string.Equals(report.OwnerId, userId, StringComparison.Ordinal);
        var isViewer = !isOwner && report.AccessGrants.Any(g =>
            string.Equals(g.UserId, userId, StringComparison.Ordinal)
            && string.Equals(g.Permission, "viewer", StringComparison.Ordinal));

        var canRead = isOwner || isViewer;
        return new ReportAccessEvaluation(
            canRead,
            new ReportCapabilitiesDto(
                CanEdit: isOwner,
                CanRefresh: isOwner,
                CanShare: isOwner && access.CanShare,
                CanViewSql: canRead && currentUser.CanViewSql));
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
