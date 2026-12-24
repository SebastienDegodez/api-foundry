using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs open to a partner company when it was exported (FR-601): those the administrator sees in the catalogue, by name, and how
/// many they do not: private to their owner team (A5.2, NFR-A02), or absent from the catalogue that day. Counted together and never
/// named: two numbers would tell an API made private from one that left.
/// </summary>
public sealed record ExportedOpenings(IReadOnlyList<ApiName> Named, int Unnamed)
{
    /// <summary>What a person who sees these entries of the catalogue exports of these open APIs, sorted.</summary>
    public static ExportedOpenings Of(IReadOnlySet<ApiName> open, CatalogueEntries seen)
    {
        ApiName[] named = [.. seen.Select(entry => entry.Name()).Where(open.Contains).OrderBy(api => api.Value, StringComparer.Ordinal)];
        return new(named, open.Count - named.Length);
    }
}
