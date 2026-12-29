using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Gathers the folders of the APIs Microcks serves, for the passes that read what a team writes there. Microcks forgets where a contract comes from, from an
/// import that fails to the next one that succeeds: the folders kept by the last pass stand for it meanwhile. An API that is only proposed, or that Microcks does not serve, is not among them.
/// </summary>
internal static class LastKnownFolders
{
    /// <summary>The folders each contract is imported from, all versions of an API together, and those <paramref name="before"/> gives for an API without any.</summary>
    internal static async Task<KnownFolders> AmongAsync(CatalogueEntries entries, ILookup<ApiIdentity, RepositoryFolder> imported, Func<ApiName, Task<ValueList<KnownFolder>>> before)
    {
        var known = imported.GroupBy(api => api.Key.Name).ToDictionary(api => api.Key, api => Sorted(api.SelectMany(folders => folders)));
        foreach (var api in entries.Where(entry => entry.Proposal is null).Select(entry => entry.Api.Identity))
        {
            known[api.Name] = known.TryGetValue(api.Name, out var folders) ? OwnFirst(imported[api], folders) : await before(api.Name);
        }

        return new KnownFolders(known);
    }

    private static ValueList<KnownFolder> OwnFirst(IEnumerable<RepositoryFolder> own, ValueList<KnownFolder> folders) =>
        [.. own.Take(1).Select(folder => folder.OnAnyBranch()).Concat(folders).Distinct()];

    /// <summary>In an order of their own: only the first folder of an API, its own, follows the one Microcks gives its importers in.</summary>
    private static ValueList<KnownFolder> Sorted(IEnumerable<RepositoryFolder> folders) =>
        [.. folders.Select(folder => folder.OnAnyBranch()).Distinct().OrderBy(folder => folder.Repository.Value + "/" + folder.Path, StringComparer.Ordinal)];
}
