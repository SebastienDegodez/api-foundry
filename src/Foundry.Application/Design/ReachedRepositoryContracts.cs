using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The isolation of the repositories (§11 Isolation), in one place: the contract file of a repository is read only when the
/// team space reaches that repository, its settings allowing it and no administrator binding it to another team (the
/// decision of <see cref="Foundry.Domain.TeamContext.AllowedRepositories.Reaches"/>). A repository it does not reach is never
/// read and its contract is refused as an absent file, so the answer never tells whether another team's repository exists.
/// A pure static: the ports are passed in.
/// </summary>
internal static class ReachedRepositoryContracts
{
    /// <summary>The contract at that location as the team space may read it, or <see cref="RepositoryContractNotFoundException"/>.</summary>
    internal static async ValueTask<ContractDocument> ReadAsync(
        IDesignRepositoryReads reads, IRepositoryContractsGateway repositories, TeamSpaceId teamSpaceId, ContractLocation location,
        CancellationToken cancellationToken)
    {
        var reaches = (await reads.SettingsOfAsync(teamSpaceId, cancellationToken)).Reaches(location.Branch.Repository, () => reads.BoundTo(teamSpaceId));
        return ContractDocument.OfRepository(location, reaches ? await repositories.ContractAtAsync(location, cancellationToken) : null);
    }

    /// <summary>
    /// The contract at that location as the team space may change it: read as <see cref="ReadAsync"/> reads it, then refused
    /// with <c>RepositoryOwnedByAnotherTeam</c> when an administrator bound the repository to another team, and with
    /// <c>ApiOwnedByAnotherTeam</c> when Microcks gives its API to another team.
    /// </summary>
    internal static async ValueTask<ContractDocument> ChangeableAsync(
        IExampleOwnershipReads sources, TeamSpaceId teamSpaceId, ContractLocation location, CancellationToken cancellationToken)
    {
        var contract = await ReadAsync(sources.TeamReads(), sources.Repositories(), teamSpaceId, location, cancellationToken);
        var repository = location.Branch.Repository;
        (await sources.Owners().OwnerOfAsync(repository, cancellationToken)).RequireChangeBy(teamSpaceId, repository);
        await sources.Owned().RequireChangeOfAsync(teamSpaceId, contract, cancellationToken);
        return contract;
    }
}
