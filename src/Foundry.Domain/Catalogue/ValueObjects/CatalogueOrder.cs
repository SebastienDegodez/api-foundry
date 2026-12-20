namespace Foundry.Domain.Catalogue;

/// <summary>
/// The order of the catalogue a person chooses (FR-101, NFR-03, EP-001-S19): by name, regardless of case, as the entries
/// are kept; or by last verification, the API whose contract / traffic divergences were checked most recently first, an
/// API never checked (no traffic observed) after every checked one, and APIs checked at the same moment by name.
/// </summary>
public sealed class CatalogueOrder
{
    private readonly Func<IEnumerable<CatalogueEntry>, IEnumerable<CatalogueEntry>> sorts;

    private CatalogueOrder(Func<IEnumerable<CatalogueEntry>, IEnumerable<CatalogueEntry>> sorts)
    {
        this.sorts = sorts;
    }

    /// <summary>By name, regardless of case: the order the catalogue keeps.</summary>
    /// <remarks>Built at each reading, so that a test reaches its constructor (a static instance is built once, before any mutant runs).</remarks>
    public static CatalogueOrder ByName => new(entries => entries);

    /// <summary>The most recently verified first, the never verified last; the order by name between equals.</summary>
    public static CatalogueOrder ByLastVerification => new(entries => entries.OrderByDescending(entry => entry.LastVerifiedAt()));

    /// <summary>These entries, kept by name, in this order.</summary>
    internal IEnumerable<CatalogueEntry> Sort(IEnumerable<CatalogueEntry> entries) => sorts(entries);
}
