using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignServedHosts"/> (E2.17): the hosts the contracts of a team space are served at, and
/// the sources that did not answer, as plain records. Its reading is <see cref="ServedHostNames.Of"/>. No entry point: Traffic
/// observation's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ServedHostsOfDesign(ITeamContractSources sources, IContractServers servers) : IDesignServedHosts
{
    public PublishedServedHosts ServedHostsOf(TeamSpaceId teamSpaceId)
    {
        var names = ServedHostNames.Of(sources.Of(teamSpaceId), servers.HostsOf, servers.QueryKeysOf);
        return new PublishedServedHosts(names.Hosts, names.Unreached, names.QueryKeys);
    }
}
