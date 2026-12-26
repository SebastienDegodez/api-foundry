using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// A person of a team who validates the claim of another one (A4.6), as their membership stands at that very moment: the team spaces they
/// belong to, directly or by a group, a reader's included, and among them those they contribute to.
/// </summary>
public sealed record ClaimValidator(IReadOnlyCollection<TeamSpaceId> Spaces, IReadOnlyCollection<TeamSpaceId> Contributed)
{
    /// <summary>Whether they contribute to another space than this one: a reader validates nothing.</summary>
    internal bool ContributesBeside(TeamSpaceId claiming) => Contributed.Any(space => space != claiming);

    /// <summary>What keeps them from answering a claim of this space, whatever the claim; none when nothing does.</summary>
    internal ClaimObstacle? ObstacleBefore(TeamSpaceId claiming) =>
        Spaces.Contains(claiming) ? ClaimObstacle.MemberOfClaimingTeam
        : ContributesBeside(claiming) ? null
        : ClaimObstacle.OtherTeamNeeded;
}
