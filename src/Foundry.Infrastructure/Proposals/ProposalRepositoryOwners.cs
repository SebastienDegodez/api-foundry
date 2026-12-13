using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's port <see cref="IRepositoryOwners"/> answered by Team context's <see cref="IdentifyRepositoryOwnerUseCase"/>
/// (§11 Isolation, E4.3): the team spaces a repository is bound to, common when none.
/// </summary>
public sealed class ProposalRepositoryOwners(IdentifyRepositoryOwnerUseCase owners) : IRepositoryOwners
{
    public ApiOwner OwnerOf(RepositoryName repository) => owners.Identify(repository);
}
