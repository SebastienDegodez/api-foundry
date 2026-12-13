using Foundry.Application.Design.Published;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Traffic observation's port <see cref="IApiHosts"/> answered by Test design's published query
/// <see cref="IDesignServedHosts"/> (E2.17): the plain hosts translated into <see cref="ServedHosts"/>, the scope rule (a
/// refusal when a contract source did not answer, <see cref="ContractSourcesUnreachableException"/>) being
/// <see cref="ServedHostsOfContracts.Open"/>.
/// </summary>
public sealed class ContractServedHosts(IDesignServedHosts servedHosts) : IApiHosts
{
    public ServedHosts ServedTo(TeamSpaceId teamSpaceId)
    {
        var served = servedHosts.ServedHostsOf(teamSpaceId);
        return ServedHostsOfContracts.Open(
            served.Hosts,
            served.Unreached,
            served.QueryKeys.Select(keys => KeyValuePair.Create(keys.Key, (IEnumerable<string>)keys.Value)));
    }
}
