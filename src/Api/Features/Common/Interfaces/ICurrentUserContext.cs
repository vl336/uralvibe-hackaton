namespace HrAssistant.Api.Features.Common.Interfaces;

public interface ICurrentUserContext
{
    string UserId { get; }
    string Role { get; }
    bool CanViewSql { get; }
}
