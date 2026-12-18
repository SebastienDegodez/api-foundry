using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>An operation a proposed version breaks, and the services of the team noticed that call it (FR-303): names only.</summary>
public sealed record NoticedOperation(OperationName Operation, CallingServices Services)
{
    /// <summary>Its verb and path, as <c>diff.classifier v1</c> names it.</summary>
    public OperationKey Key() => Operation.Key;

    /// <summary>Whether a service calls it.</summary>
    public bool IsCalled() => !Services.IsEmpty();

    /// <summary>The team spaces that declare one of the services that call it (Q1).</summary>
    public IEnumerable<TeamSpaceId> TeamsToNotify(ServiceTeams teams) => Services.TeamsAmong(teams);

    /// <summary>The same operation, with only the services this team space declares.</summary>
    public NoticedOperation ForTeam(TeamSpaceId team, ServiceTeams teams) => this with { Services = Services.DeclaredBy(team, teams) };
}
