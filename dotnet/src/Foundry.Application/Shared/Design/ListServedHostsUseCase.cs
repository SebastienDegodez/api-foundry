using System.Collections.ObjectModel;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Open host service: the hosts the servers of every contract of the team space name
/// (<see cref="ListTeamContractsUseCase"/>), whichever team owns its API, lower-case, sorted, without duplicates (E2.17),
/// and the sources that did not answer, and, for each host, the query parameters the contracts served at it declare as
/// API keys: a contract served elsewhere declares none there. For Traffic observation's HAR import. Reads only.
/// Port of the Java <c>ListServedHostsHandler</c> (its query record dropped).
/// </summary>
public sealed class ListServedHostsUseCase(ListTeamContractsUseCase teamContracts, IContractServers servers)
{
    public ServedHostNames List(TeamSpaceId teamSpaceId)
    {
        var contracts = teamContracts.List(teamSpaceId);
        List<ContractDocument> documents = [.. contracts.Contracts.Select(contract => new ContractDocument(contract.Artifact, contract.Content))];
        return new ServedHostNames(Sorted(documents.SelectMany(servers.HostsOf)), [.. contracts.Unreached], QueryKeysByHost(documents));
    }

    private ReadOnlyDictionary<string, IReadOnlyList<string>> QueryKeysByHost(List<ContractDocument> documents)
    {
        var keys = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        documents.ForEach(document =>
        {
            var declared = servers.QueryKeysOf(document);
            Sorted(servers.HostsOf(document)).ToList().ForEach(host =>
                keys[host] = keys.TryGetValue(host, out var known) ? Sorted(known.Concat(declared)) : Sorted(declared));
        });
        return new ReadOnlyDictionary<string, IReadOnlyList<string>>(keys);
    }

    private static IReadOnlyList<string> Sorted(IEnumerable<string> names) =>
        [.. new SortedSet<string>(names.Select(name => PlainText.LowerCaseRoot(PlainText.Strip(name))).Where(name => name.Length > 0), StringComparer.Ordinal)];
}
