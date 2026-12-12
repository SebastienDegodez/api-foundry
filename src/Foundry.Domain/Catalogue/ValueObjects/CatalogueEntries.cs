using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs of the catalogue, first-class collection (FR-101, FR-102): one entry per API name, the one
/// <see cref="VersionPrecedence"/> ranks first with its owner and its import date, sorted by name regardless of case.
/// Names are told apart exactly: <c>Orders</c> and <c>orders</c> are two entries.
/// </summary>
public sealed class CatalogueEntries : IEnumerable<CatalogueEntry>
{
    private static readonly Comparer<ApiName> Alphabetical = Comparer<ApiName>.Create(CompareNames);

    private readonly IReadOnlyList<CatalogueEntry> entries;

    private CatalogueEntries(IEnumerable<CatalogueEntry> entries)
    {
        this.entries = [.. entries];
    }

    /// <summary>The catalogue before its first pass: no API.</summary>
    public static CatalogueEntries None { get; } = new([]);

    /// <summary>The entries of these imported APIs: the most recent of each name, in alphabetical order.</summary>
    public static CatalogueEntries MostRecentOf(IEnumerable<CatalogueEntry> imports) =>
        new(imports.GroupBy(entry => entry.Name()).Select(MostRecent).OrderBy(entry => entry.Name(), Alphabetical));

    /// <summary>The entries the filter keeps, in the same order.</summary>
    public CatalogueEntries KeptBy(CatalogueFilter filter) => new(entries.Where(filter.Keeps));

    /// <summary>The state of the audit of the API of the same name as this entry; never audited when there is none.</summary>
    public CatalogueAudit AuditOf(CatalogueEntry entry) =>
        entries.Where(entry.IsTheSameApiAs).Select(kept => kept.Audit).FirstOrDefault(CatalogueAudit.None);

    public IEnumerator<CatalogueEntry> GetEnumerator() => entries.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static CatalogueEntry MostRecent(IEnumerable<CatalogueEntry> versions) => versions.Aggregate(VersionPrecedence.First);

    private static int CompareNames(ApiName? name, ApiName? other)
    {
        var ignoringCase = string.Compare(name?.Value, other?.Value, StringComparison.OrdinalIgnoreCase);
        return ignoringCase != 0 ? ignoringCase : string.CompareOrdinal(name?.Value, other?.Value);
    }
}
