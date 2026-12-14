using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceRepositoryOwners"/>: who owns a repository, the team spaces the administrator
/// bound it to; common when it is bound to none or names no repository (§11 Isolation, E4.3). No entry point: the downstream
/// adapters of Test design, Proposal and Contract audits call it through the interface.
/// </summary>
public sealed class TeamSpaceRepositoryOwners(IInstanceBindings bindings) : ITeamSpaceRepositoryOwners
{
    public ApiOwner OwnerOf(RepositoryName? repository) =>
        repository is null ? ApiOwner.Common() : bindings.Owners().OwnerOf(repository);

    /// <summary>The bindings are held in memory by the instance, so this twin reads them without waiting on anything.</summary>
    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName? repository, CancellationToken cancellationToken) =>
        ValueTask.FromResult(OwnerOf(repository));
}
