using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The role a person has in each team space they may enter (A2.2): one without a role in a team space does not belong to it, a
/// reader sees it and changes nothing there.
/// </summary>
public sealed class UserRoles
{
    private readonly IReadOnlyList<(TeamSpaceId Space, SpaceRole Role)> held;

    private UserRoles(IEnumerable<(TeamSpaceId Space, SpaceRole Role)> held)
    {
        this.held = [.. held];
    }

    /// <summary>The team spaces the person belongs to.</summary>
    public IReadOnlyList<TeamSpaceId> Spaces => [.. held.Select(one => one.Space)];

    /// <summary>The team spaces where the person may change something: every one where they are more than a reader.</summary>
    public IReadOnlyList<TeamSpaceId> ChangeableSpaces => [.. held.Where(one => one.Role >= SpaceRole.Contributor).Select(one => one.Space)];

    /// <summary>The team spaces whose APIs the person manages: those they administer.</summary>
    public IReadOnlyList<TeamSpaceId> ManageableSpaces => [.. held.Where(one => one.Role == SpaceRole.Administrator).Select(one => one.Space)];

    /// <summary>The role left to a personal token: in its team space alone, never stronger than its permission allows (A6.1).</summary>
    internal UserRoles Within(TokenScope scope) =>
        new(held.Where(one => one.Space == scope.Space).Select(one => (one.Space, one.Role < scope.StrongestRole ? one.Role : scope.StrongestRole)));

    internal static UserRoles Of(IEnumerable<(TeamSpaceId Space, SpaceRole? Role)> roles) =>
        new(roles.SelectMany(one => one.Role is { } role ? [(one.Space, role)] : Array.Empty<(TeamSpaceId, SpaceRole)>()));
}
