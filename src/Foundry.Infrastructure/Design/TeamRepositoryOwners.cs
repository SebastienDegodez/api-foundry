using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IRepositoryOwners"/> answered by Team context's <see cref="IdentifyRepositoryOwnerUseCase"/>
/// (§11 Isolation): the team spaces a repository is bound to, common when none.
/// </summary>
public sealed class TeamRepositoryOwners(IdentifyRepositoryOwnerUseCase owners) : IRepositoryOwners
{
    public ApiOwner OwnerOf(RepositoryName? repository) => owners.Identify(repository);
}
