using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's port <see cref="IContractsOfTeamSpace"/> answered by the published queries of the catalogue (<see cref="ITeamSpaceApis"/>), of Test
/// design (<see cref="IDesignTeamContracts"/>, the contracts of the repository of the team space), of Team context (<see cref="ITeamSpaceContracts"/>, the
/// repository it declares, which tells the forge that does not answer) and of the contract governance (<see cref="IContractIdentities"/>, the API each one is of).
/// </summary>
internal sealed class RepositoryEvolvedContracts(IApisOfTeamSpace apis, IDesignTeamContracts contracts, ITeamSpaceContracts declared, IContractIdentities identities) : IContractsOfTeamSpace
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => apis.OwnedByAsync(space, cancellationToken);

    public async Task<EvolvedContractFile?> FileOfAsync(TeamSpaceId space, ApiIdentity api, CancellationToken cancellationToken)
    {
        var found = await contracts.TeamContractsOfAsync(space, cancellationToken);
        if (found.Repository is not { } repository)
        {
            // Test design names no repository when the forge does not answer.
            return found.Unreached.Contains(PublishedContractSources.Git) && await declared.DeclaredFilesOfAsync(space, cancellationToken) is { } silent
                ? throw new ForgeUnavailableException(silent.Repository.Forge)
                : null;
        }

        var files = found.Contracts.Where(contract => contract.Source == PublishedContractSources.Git)
            .Select(contract => (File: contract, Identity: identities.Identify(contract.Content.TrimStart(YamlComments.ByteOrder))))
            .Where(read => read.Identity?.Name == api.Name.Value).ToArray();
        if (files.Length == 0)
        {
            return null;
        }

        var file = files.OrderByDescending(read => read.Identity!.Version == api.Version.Value).First().File;
        var words = SearchedContracts.WordsOf(file.Content) ?? throw new EvolutionOutdatedException(api.Name);
        return new(new(new RepositoryBranch(repository, new BranchName(PublishedContractSources.MainBranch)), new DocumentPath(file.Artifact)), new(file.Content, words));
    }
}
