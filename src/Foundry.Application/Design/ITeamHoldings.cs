using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the team spaces hold, the repositories bound to them (<see cref="IRepositoryOwners"/>) and the APIs assigned to them
/// (A4.1), which together tell the owner of an API (§11 Isolation). Answered through Team context's published
/// <c>ITeamSpaceRepositoryOwners</c>.
/// </summary>
public interface ITeamHoldings : IRepositoryOwners
{
    /// <summary>The APIs an administrator assigned to a team space, whoever holds their repository.</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);
}
