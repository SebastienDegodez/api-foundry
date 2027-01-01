using Foundry.Application.Catalogue.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Composition of the owners and of the contracts that tell nothing of a private API (A5.3), written once for the modules that need them. The catalogue, which
/// the host adds after, answers which are private: asked when first resolved.
/// </summary>
internal static class OwnersKeepingPrivateApisModule
{
    internal static void TryAddContractOwners(this IServiceCollection services) =>
        services.TryAddSingleton<IContractOwners>(provider => new ContractOwnersKeepingPrivateApis(
            new OwnedApis(provider.GetRequiredService<IMicrocksContractsGateway>(), provider.GetRequiredService<ITeamHoldings>(), provider.GetRequiredService<IContractReaderGateway>()),
            provider.GetRequiredService<IContractReaderGateway>(),
            provider.GetRequiredService<ITeamSpaceApis>(), provider.GetRequiredService<IUserAuthorization>()));

    internal static void TryAddTeamContracts(this IServiceCollection services)
    {
        services.TryAddSingleton<IWholeTeamContractSources, TeamContractSourcesReader>();
        services.TryAddSingleton<ITeamContractSources>(provider => new TeamContractsKeepingPrivateApis(
            provider.GetRequiredService<IWholeTeamContractSources>(), provider.GetRequiredService<ITeamSpaceApis>(), provider.GetRequiredService<IUserAuthorization>()));
    }

    internal static void TryAddProposalOwners(this IServiceCollection services) =>
        services.TryAddSingleton<Foundry.Application.Proposal.IRepositoryOwners>(provider => new OwnersKeepingPrivateApis(
            new ProposalRepositoryOwners(provider.GetRequiredService<ITeamSpaceRepositoryOwners>()),
            provider.GetRequiredService<ITeamSpaceApis>(), provider.GetRequiredService<IUserAuthorization>()));
}
