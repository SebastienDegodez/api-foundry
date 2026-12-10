using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The internal view of the catalogue (FR-101, FR-102): one entry per API name, the one <see cref="VersionPrecedence"/>
/// ranks first with its owner and its import date, sorted by name regardless of case; and the date of the pass of the
/// projection that read them. Names are told apart exactly: <c>Orders</c> and <c>orders</c> are two entries.
/// </summary>
public sealed class InternalCatalogue
{
    private static readonly Comparer<ApiName> Alphabetical = Comparer<ApiName>.Create(CompareNames);

    private InternalCatalogue(IReadOnlyList<CatalogueEntry> entries, DateTimeOffset projectedAt)
    {
        Entries = entries;
        ProjectedAt = projectedAt;
    }

    public IReadOnlyList<CatalogueEntry> Entries { get; }

    public DateTimeOffset ProjectedAt { get; }

    /// <summary>The catalogue of these imported APIs, as the pass made at <paramref name="projectedAt"/> read them.</summary>
    public static InternalCatalogue Of(IEnumerable<CatalogueEntry> entries, DateTimeOffset projectedAt) =>
        new([.. entries.GroupBy(entry => entry.Name()).Select(MostRecent).OrderBy(entry => entry.Name(), Alphabetical)], projectedAt);

    private static CatalogueEntry MostRecent(IEnumerable<CatalogueEntry> versions) => versions.Aggregate(VersionPrecedence.First);

    private static int CompareNames(ApiName? name, ApiName? other)
    {
        var ignoringCase = string.Compare(name?.Value, other?.Value, StringComparison.OrdinalIgnoreCase);
        return ignoringCase != 0 ? ignoringCase : string.CompareOrdinal(name?.Value, other?.Value);
    }
}
