using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignTeamContracts"/>: the contracts a team space may audit, and one contract of its
/// repository, read through the port <see cref="ITeamContractSources"/>, as plain records. No entry point: Contract
/// governance's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class TeamContractsOfDesign(ITeamContractSources sources) : IDesignTeamContracts
{
    public PublishedTeamContracts TeamContractsOf(TeamSpaceId teamSpaceId)
    {
        var found = sources.Of(teamSpaceId);
        return new PublishedTeamContracts(
            [.. found.Contracts.Select(contract => new PublishedTeamContract(contract.Source, contract.Artifact, contract.Content, contract.Owner))],
            found.Unreached,
            found.Repository);
    }

    public async ValueTask<PublishedTeamContracts> TeamContractsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var found = await sources.OfAsync(teamSpaceId, cancellationToken);
        return new PublishedTeamContracts(
            [.. found.Contracts.Select(contract => new PublishedTeamContract(contract.Source, contract.Artifact, contract.Content, contract.Owner))],
            found.Unreached,
            found.Repository);
    }

    public async ValueTask<PublishedRepositoryContract?> ContractAtAsync(TeamSpaceId teamSpaceId, string artifact, CancellationToken cancellationToken) =>
        await sources.AtAsync(teamSpaceId, artifact, cancellationToken) is { } found ? new PublishedRepositoryContract(found.Content, found.Repository) : null;

    public PublishedRepositoryContract? ContractAt(TeamSpaceId teamSpaceId, string artifact) =>
        sources.At(teamSpaceId, artifact) is { } found ? new PublishedRepositoryContract(found.Content, found.Repository) : null;
}
