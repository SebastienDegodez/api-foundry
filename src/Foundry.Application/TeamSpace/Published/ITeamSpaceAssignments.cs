using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query of Team context's assignments (§11 Isolation, A4.1): the APIs an administrator assigned to a team space,
/// which tell their owner before their repositories do (<see cref="AssignedApis.OwnerOf"/>). Read again on every call, never kept, so
/// that every replica sees a decision at its next request; fails with <see cref="ApiAssignmentsUnreadableException"/> when they cannot be
/// told. Implemented by TeamSpaceAssignments of Team context.
/// </summary>
public interface ITeamSpaceAssignments
{
    /// <summary>The APIs assigned now.</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);
}
