using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// The rule of the HAR import's scope (E2.17): the hosts the contracts of a team space are served at, or a refusal when a
/// contract source did not answer, since a recording could then be imported out of scope. A pure static: the adapter that
/// reads Test design's published hosts passes them in.
/// </summary>
public static class ServedHostsOfContracts
{
    /// <summary>The hosts of the contracts, refused with <see cref="ContractSourcesUnreachableException"/> when any source did not answer.</summary>
    public static ServedHosts Open(IReadOnlyList<string> hosts, IReadOnlyList<string> unreached, IEnumerable<KeyValuePair<string, IEnumerable<string>>> queryKeys) =>
        unreached.Count > 0
            ? throw new ContractSourcesUnreachableException(unreached)
            : ServedHosts.Named(hosts, queryKeys);
}
