using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The folders of each API, first-class collection: those its contract is imported from, its own first, or the last ones known while no importer names it. What a
/// team writes in one may tell of any API that has it.
/// </summary>
public sealed class KnownFolders(IReadOnlyDictionary<ApiName, ValueList<KnownFolder>> folders)
{
    /// <summary>The folders of this API; none when its contract never came from one.</summary>
    public ValueList<KnownFolder> Of(ApiName api) => folders.GetValueOrDefault(api) ?? [];

    /// <summary>The other APIs with the own folder of this one, by name.</summary>
    public ValueList<ApiName> SharingWith(ApiName api) =>
        [.. Of(api).Take(1).SelectMany(In).Where(name => name != api).OrderBy(name => name.Value, StringComparer.Ordinal)];

    /// <summary>
    /// The same, with those of these APIs, told to share it before, that are served and whose folders are not known: guides kept before the folders
    /// were stay hidden from the first pass on.
    /// </summary>
    public ValueList<ApiName> StillSharingWith(ApiName api, ValueList<ApiName> before) =>
        [.. SharingWith(api).Union(before.Where(IsNowhereKnown)).OrderBy(name => name.Value, StringComparer.Ordinal)];

    private bool IsNowhereKnown(ApiName api) => folders.TryGetValue(api, out var known) && known.Count == 0;

    private IEnumerable<ApiName> In(KnownFolder folder) => folders.Where(api => api.Value.Any(folder.IsThatOf)).Select(api => api.Key);
}
