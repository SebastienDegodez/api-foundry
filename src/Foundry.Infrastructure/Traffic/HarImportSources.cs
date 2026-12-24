using Foundry.Application.Design.Published;
using Foundry.Application.Shared;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Traffic observation's port <see cref="IHarImportSources"/> answered by Test design's published query
/// <see cref="IDesignServedHosts"/> (E2.17): the plain hosts translated into <see cref="ServedHosts"/>, the scope rule (a
/// refusal when a contract source did not answer, <see cref="ContractSourcesUnreachableException"/>) being
/// <see cref="ServedHosts.Open"/>.
/// </summary>
internal sealed class HarImportSources(IDesignServedHosts servedHosts, IUserAuthorization user) : IHarImportSources
{
    public IUserAuthorization User() => user;

    public async ValueTask<ServedHosts> ServedToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var served = await servedHosts.ServedHostsOfAsync(teamSpaceId, cancellationToken);
        return ServedHosts.Open(
            served.Hosts,
            served.Unreached,
            served.QueryKeys.Select(keys => KeyValuePair.Create(keys.Key, (IEnumerable<string>)keys.Value)));
    }
}
