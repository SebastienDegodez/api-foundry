using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The other APIs whose contract is in the folder of an API, for what its team writes there and that may tell of any of them: from the folders every contract
/// is imported from, and the entries of the catalogue. Microcks forgets where a contract comes from, from an import that fails to the next one that succeeds: an
/// API known there before stays, as long as the catalogue holds it.
/// </summary>
internal sealed class FolderNeighbours(ILookup<ApiIdentity, RepositoryFolder> imported, CatalogueEntries entries)
{
    private readonly HashSet<ApiName> located = [.. imported.Select(api => api.Key.Name)];

    /// <summary>
    /// The neighbours of this API, by name, whatever the version or the branch. None of those known before is let go while no importer names the contract of the
    /// API itself: its folder is then unknown.
    /// </summary>
    internal ValueList<ApiName> Of(ApiIdentity api, IEnumerable<ApiName> before)
    {
        var folder = imported[api].FirstOrDefault();
        var beside = imported.Where(one => one.Any(other => other.IsThatOf(folder))).Select(one => one.Key.Name);
        var still = before.Where(name => entries.Holds(name) && (folder is null || !located.Contains(name)));
        return [.. beside.Union(still).Where(name => name != api.Name).OrderBy(name => name.Value, StringComparer.Ordinal)];
    }
}
