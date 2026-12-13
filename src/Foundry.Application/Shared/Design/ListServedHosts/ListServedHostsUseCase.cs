using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Open host service: the hosts the servers of every contract of the team space name
/// (<see cref="ITeamContractSources"/>), whichever team owns its API, lower-case, sorted, without duplicates (E2.17),
/// and the sources that did not answer, and, for each host, the query parameters the contracts served at it declare as
/// API keys: a contract served elsewhere declares none there. For Traffic observation's HAR import. Reads only.
/// </summary>
public sealed class ListServedHostsUseCase(ITeamContractSources teamContracts, IContractServers servers)
{
    public ServedHostNames List(TeamSpaceId teamSpaceId) =>
        ServedHostNames.Of(teamContracts.Of(teamSpaceId), servers.HostsOf, servers.QueryKeysOf);
}
