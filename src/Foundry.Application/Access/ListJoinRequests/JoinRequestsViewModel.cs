using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The requests that wait for an answer of the person, the oldest first, and whether they may answer any: they administer a team space, or the instance.</summary>
public sealed record JoinRequestsViewModel(bool Answerable, IReadOnlyList<JoinRequestViewModel> Requests);

/// <summary>
/// One request: the team space and its name, who asks, by the name of their identity and by their address, since when, the role proposed and whether the space
/// has no administrator of its own.
/// </summary>
public sealed record JoinRequestViewModel(
    Guid Id, string Space, string? DisplayName, string Person, string Address, DateTimeOffset At, SpaceRole ProposedRole, bool WithoutAdministrator)
{
    internal static JoinRequestViewModel Of(JoinEntry asked, SpaceName? name, bool withoutAdministrator)
    {
        var ((_, (id, (space, person))), (trace, _)) = asked;
        return new(id.Value, space.Value, name?.Value, trace.Person, person.Value, trace.At, JoinRequests.ProposedRole, withoutAdministrator);
    }
}
