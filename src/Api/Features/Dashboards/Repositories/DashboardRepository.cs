using HrAssistant.Api.Features.Common.Interfaces;
using HrAssistant.Data.Contexts;
using HrAssistant.Data.Entities;
using HrAssistant.Features.Common.Contracts;
using HrAssistant.Features.Common.Exceptions;
using HrAssistant.Features.Dashboards.DTOs.Responses;
using HrAssistant.Features.Dashboards.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HrAssistant.Features.Dashboards.Repositories;

internal sealed class DashboardRepository(
    HrAssistantDbContext db,
    ICurrentUserContext user,
    IAnalyticsAccessProvider accessProvider,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<DashboardSummary>> ListAsync(Guid? conversationId, CancellationToken cancellationToken)
    {
        var ownerId = Guid.Parse(user.UserId);
        var scope = (await GetAccessAsync(cancellationToken)).ScopeKey;
        var dashboards = db.Dashboards.AsNoTracking()
            .Where(item => item.OwnerId == ownerId && item.AccessScope == scope);
        if (conversationId is { } id)
        {
            dashboards = dashboards.Where(item => item.ConversationId == id);
        }

        return await dashboards
            .OrderByDescending(item => item.UpdatedAt)
            .ThenBy(item => item.Id)
            .Select(item => new DashboardSummary(
                item.Id, item.ConversationId, item.Title, item.UpdatedAt, item.Version, item.WidgetCount))
            .ToListAsync(cancellationToken);
    }

    public async Task<DashboardEntry> CreateAsync(Guid conversationId, string title, CancellationToken cancellationToken)
    {
        var access = await GetAccessAsync(cancellationToken);
        var board = new Dashboard
        {
            Id = $"dash_{Guid.NewGuid():N}",
            OwnerId = Guid.Parse(user.UserId),
            ConversationId = conversationId,
            AccessScope = access.ScopeKey,
            Title = title
        };
        return new DashboardEntry(board, CanEdit: true, CanShare: access.CanShare);
    }

    public async Task<DashboardEntry> GetAsync(
        string id, CancellationToken cancellationToken, string? shareToken = null)
    {
        var access = await GetAccessAsync(cancellationToken);
        var board = await db.Dashboards.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new AgentException("Дашборд не найден.", StatusCodes.Status404NotFound);
        var owner = board.OwnerId == Guid.Parse(user.UserId);
        var shared = !string.IsNullOrEmpty(shareToken) && board.ShareToken == shareToken;
        if (board.AccessScope != access.ScopeKey || (!owner && !shared))
        {
            throw new AgentException("Нет доступа к дашборду.", StatusCodes.Status403Forbidden);
        }

        return new DashboardEntry(board, CanEdit: owner, CanShare: owner && access.CanShare);
    }

    public Task SaveAsync(Dashboard board, CancellationToken cancellationToken)
    {
        if (board.Version == 0)
        {
            db.Dashboards.Add(board);
        }

        board.UpdatedAt = clock.GetUtcNow();
        board.Version++;
        return CommitAsync(cancellationToken);
    }

    public Task DeleteAsync(Dashboard board, CancellationToken cancellationToken)
    {
        db.Dashboards.Remove(board);
        return CommitAsync(cancellationToken);
    }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new AgentException(
                "Дашборд или отчёт уже изменён. Откройте актуальную версию.", StatusCodes.Status409Conflict, exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new AgentException(
                "Запись уже сохранена в другой вкладке. Обновите страницу.", StatusCodes.Status409Conflict, exception);
        }
    }

    private async Task<AnalyticsAccess> GetAccessAsync(CancellationToken cancellationToken)
    {
        var access = await accessProvider.GetAsync(cancellationToken);
        return access.IsAllowed
            ? access
            : throw new AgentException("Нет доступа к данным аналитики.", StatusCodes.Status403Forbidden);
    }
}
