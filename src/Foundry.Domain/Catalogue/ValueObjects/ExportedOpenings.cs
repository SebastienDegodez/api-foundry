using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs open to a partner company when it was exported (FR-601): those the administrator sees, by name, and how many they do
/// not see, private to their owner team (A5.2, NFR-A02), counted and never named.
/// </summary>
public sealed record ExportedOpenings(IReadOnlyList<ApiName> Named, int Unnamed)
{
    /// <summary>
    /// What a person these names are hidden from exports of these open APIs, sorted; one the catalogue does not hold any more is
    /// left out, as nobody could open it.
    /// </summary>
    public static ExportedOpenings Of(IReadOnlySet<ApiName> open, IReadOnlySet<ApiName> hidden, CatalogueEntries held) => new(
        [.. held.Select(entry => entry.Name()).Where(api => open.Contains(api) && !hidden.Contains(api)).OrderBy(api => api.Value, StringComparer.Ordinal)],
        open.Count(hidden.Contains));
}
