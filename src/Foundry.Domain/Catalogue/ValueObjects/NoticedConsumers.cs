using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// Who an operation a proposed version breaks is noticed to (FR-303): the services seen calling it, and the team spaces
/// subscribed to it by declaration. Names only.
/// </summary>
public sealed record NoticedConsumers(CallingServices Services, IReadOnlyList<TeamSpaceId> Subscribers)
{
    /// <summary>Whether nobody is noticed: no service calls it and no team is subscribed to it.</summary>
    public bool IsEmpty() => Services.IsEmpty() && Subscribers.Count == 0;

    /// <summary>Whether a team is subscribed while no service is seen: told by subscription only (the traffic first).</summary>
    public bool IsSubscribedOnly() => Services.IsEmpty() && Subscribers.Count > 0;

    /// <summary>The team spaces that declare one of the services (Q1), and those subscribed.</summary>
    public IEnumerable<TeamSpaceId> TeamsToNotify(ServiceTeams teams) => Services.TeamsAmong(teams).Concat(Subscribers);

    /// <summary>Only the services this team space declares, and this team space alone when it is subscribed.</summary>
    public NoticedConsumers ForTeam(TeamSpaceId team, ServiceTeams teams) =>
        new(Services.DeclaredBy(team, teams), [.. Subscribers.Where(subscriber => subscriber == team)]);
}
