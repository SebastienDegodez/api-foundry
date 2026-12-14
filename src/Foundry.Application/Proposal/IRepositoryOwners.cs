using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the owner of a repository, the team spaces an administrator bound it to, common when none. Proposal and decision
/// read no binding themselves: the composition root answers it through Team context's published <c>ITeamSpaceRepositoryOwners</c>
/// (§11 Isolation, E4.3).
/// </summary>
public interface IRepositoryOwners
{
    /// <summary>The owner of that repository: the team spaces bound to it, common when none.</summary>
    ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken);
}
