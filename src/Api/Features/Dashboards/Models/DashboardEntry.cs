using HrAssistant.Data.Entities;

namespace HrAssistant.Features.Dashboards.Models;

internal sealed record DashboardEntry(Dashboard Board, bool CanEdit, bool CanShare);
