using Foundry.Application.Shared.Design;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Traffic observation's port <see cref="IApiHosts"/> answered by Test design's open host service
/// <see cref="ListServedHostsUseCase"/> (E2.17): the hosts the team space's contracts are served at, with the query
/// parameters they declare as API keys, or the refusal of a contract source that did not answer
/// (<see cref="ContractSourcesUnreachableException"/>).
/// </summary>
public sealed class ContractServedHosts(ListServedHostsUseCase servedHosts) : IApiHosts
{
    public ServedHosts ServedTo(TeamSpaceId teamSpaceId)
    {
        var names = servedHosts.List(teamSpaceId);
        if (names.Unreached.Count > 0)
        {
            throw new ContractSourcesUnreachableException(names.Unreached);
        }

        return ServedHosts.Named(names.Hosts, names.QueryKeys.Select(keys => KeyValuePair.Create(keys.Key, (IEnumerable<string>)keys.Value)));
    }
}
