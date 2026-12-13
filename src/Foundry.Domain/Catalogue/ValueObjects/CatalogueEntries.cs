using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs of the catalogue, first-class collection (FR-101, FR-102): one entry per API name, the one
/// <see cref="VersionPrecedence"/> ranks first with its owner and its import date, sorted by name regardless of case.
/// Names are told apart exactly: <c>Orders</c> and <c>orders</c> are two entries. It knows the names Microcks holds in
/// one version alone: their entry is the first version of its name (FR-301, Q3).
/// </summary>
public sealed class CatalogueEntries : IEnumerable<CatalogueEntry>
{
    private static readonly Comparer<ApiName> Alphabetical = Comparer<ApiName>.Create(CompareNames);

    private readonly IReadOnlyList<CatalogueEntry> entries;
    private readonly HashSet<ApiName> firstVersions;

    private CatalogueEntries(IEnumerable<CatalogueEntry> entries, IEnumerable<ApiName> firstVersions)
    {
        this.entries = [.. entries];
        this.firstVersions = firstVersions.ToHashSet();
    }

    /// <summary>The catalogue before its first pass: no API.</summary>
    public static CatalogueEntries None { get; } = new([], []);

    /// <summary>The entries of these imported APIs: the most recent of each name, in alphabetical order.</summary>
    public static CatalogueEntries MostRecentOf(IEnumerable<CatalogueEntry> imports)
    {
        var names = imports.GroupBy(entry => entry.Name()).ToList();
        return new(
            names.Select(MostRecent).OrderBy(entry => entry.Name(), Alphabetical),
            names.Where(versions => versions.Count() == 1).Select(versions => versions.Key));
    }

    /// <summary>These entries, one per name, as a pass kept them, with the names that are a first version.</summary>
    public static CatalogueEntries Of(IEnumerable<CatalogueEntry> entries, IEnumerable<ApiName> firstVersions) =>
        new(entries.OrderBy(entry => entry.Name(), Alphabetical), firstVersions);

    /// <summary>The entries the filter keeps, in the same order.</summary>
    public CatalogueEntries KeptBy(CatalogueFilter filter) => new(entries.Where(filter.Keeps), firstVersions);

    /// <summary>The entries in this state, in the same order.</summary>
    public CatalogueEntries KeptIn(ApiState state) => new(entries.Where(state.Keeps), firstVersions);

    /// <summary>The entry of this name; none when the catalogue does not hold it.</summary>
    public CatalogueEntry? Named(ApiName name) => entries.FirstOrDefault(entry => entry.Name() == name);

    /// <summary>Whether Microcks holds this name in one version alone: its entry is the first version of its name.</summary>
    public bool IsFirstVersion(ApiName name) => firstVersions.Contains(name);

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
