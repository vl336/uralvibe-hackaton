namespace HrAssistant.Features.Common.Contracts;

public sealed record OrganizationUnit(int Id, string Name, string Path);

public interface IOrganizationDirectory
{
    IReadOnlyList<OrganizationUnit> Read(CancellationToken cancellationToken);
}
