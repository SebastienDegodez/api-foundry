using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's port <see cref="IRepositoryOwners"/> answered by Team context's published <see cref="ITeamSpaceRepositoryOwners"/>
/// (§11 Isolation, E4.3): the team spaces a repository is bound to, common when none, and the APIs assigned to one (A4.1).
/// </summary>
internal sealed class ProposalRepositoryOwners(ITeamSpaceRepositoryOwners owners) : IRepositoryOwners
{
    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => owners.AssignedAsync(cancellationToken);
}
