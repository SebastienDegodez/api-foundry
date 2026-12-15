using Foundry.Application.Shared.Design;
using System.Collections.ObjectModel;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// The hosts the contracts of a team space are served at, as plain text, lower-case, sorted, without
/// duplicates, and the sources that did not answer (<see cref="TeamContract.Microcks"/>, <see cref="TeamContract.Git"/>),
/// and, for each host, the query parameters the contracts served at it declare as API keys, lower-case, sorted, without
/// duplicates (E2.17). Its static <see cref="Of"/> reads them from the contracts found, the servers read through delegates.
/// </summary>
public sealed record ServedHostNames(
    IReadOnlyList<string> Hosts,
    IReadOnlyList<string> Unreached,
    IReadOnlyDictionary<string, IReadOnlyList<string>> QueryKeys)
{
    /// <summary>The hosts and query keys of the contracts found, the sources that did not answer named.</summary>
    public static ServedHostNames Of(
        TeamContracts contracts,
        Func<ContractDocument, IReadOnlyList<string>> hostsOf,
        Func<ContractDocument, IReadOnlyList<string>> queryKeysOf)
    {
        List<ContractDocument> documents = [.. contracts.Contracts.Select(contract => new ContractDocument(contract.Artifact, contract.Content))];
        return new ServedHostNames(Sorted(documents.SelectMany(hostsOf)), [.. contracts.Unreached], QueryKeysByHost(documents, hostsOf, queryKeysOf));
    }

    private static ReadOnlyDictionary<string, IReadOnlyList<string>> QueryKeysByHost(
        List<ContractDocument> documents,
        Func<ContractDocument, IReadOnlyList<string>> hostsOf,
        Func<ContractDocument, IReadOnlyList<string>> queryKeysOf)
    {
        var keys = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        documents.ForEach(document =>
        {
            var declared = queryKeysOf(document);
            Sorted(hostsOf(document)).ToList().ForEach(host =>
                keys[host] = keys.TryGetValue(host, out var known) ? Sorted(known.Concat(declared)) : Sorted(declared));
        });
        return new ReadOnlyDictionary<string, IReadOnlyList<string>>(keys);
    }

    private static IReadOnlyList<string> Sorted(IEnumerable<string> names) =>
        [.. new SortedSet<string>(names.Select(name => name.Trim().ToLowerInvariant()).Where(name => name.Length > 0), StringComparer.Ordinal)];
}
