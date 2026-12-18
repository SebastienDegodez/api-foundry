namespace Foundry.Domain.Catalogue;

/// <summary>
/// The internal view of the catalogue (FR-101, FR-102, FR-301): its entries (<see cref="CatalogueEntries"/>, one per API
/// name) and the pass of the projection that read them, with the comparisons of the versions proposed it kept.
/// </summary>
public sealed class InternalCatalogue
{
    private readonly CataloguePass pass;

    private InternalCatalogue(CatalogueEntries entries, CataloguePass pass)
    {
        Entries = entries;
        this.pass = pass;
    }

    public CatalogueEntries Entries { get; }

    public DateTimeOffset ProjectedAt => pass.At;

    /// <summary>The comparisons of the versions proposed before their merge, the most recent first.</summary>
    public VersionComparisons Comparisons => pass.Comparisons;

    /// <summary>The replays of the versions proposed this pass kept (FR-302).</summary>
    public VersionReplays Replays => pass.Replays;

    /// <summary>
    /// The versions proposed whose replay is to open (FR-302, Q2): each comparison whose pull request is still open, whose
    /// version has no replay yet, whose API this catalogue holds, and whose version in force has a verified example of an
    /// operation the new version keeps.
    /// </summary>
    public IEnumerable<ReplayToOpen> ReplaysToOpen() =>
        Comparisons
            .Where(comparison => !comparison.IsMerged() && Replays.Of(comparison) is null)
            .Select(comparison => Entries.Named(comparison.Api()) is { } entry ? new ReplayToOpen(comparison, entry) : null)
            .OfType<ReplayToOpen>()
            .Where(replay => !replay.Selection().IsEmpty());

    /// <summary>The same catalogue, of the same pass, with these replays.</summary>
    public InternalCatalogue WithReplays(VersionReplays replays) => new(Entries, pass with { Proposed = pass.Proposed with { Replays = replays } });

    /// <summary>The verification of this catalogue, its pass, as seen at <paramref name="now"/>.</summary>
    public CatalogueVerification VerificationAt(DateTimeOffset now) => CatalogueVerification.Of(ProjectedAt, now);

    /// <summary>The state of the audit this catalogue keeps for the API of the same name as the entry (FR-102).</summary>
    public CatalogueAudit AuditOf(CatalogueEntry entry) => Entries.AuditOf(entry);

    /// <summary>
    /// The catalogue of these imported APIs, as the pass made at <paramref name="projectedAt"/> read them, with no
    /// comparison. It expects the raw imports, every version Microcks holds of each name: it keeps the most recent of each
    /// and tells the first versions from the number of versions of a name, so entries already reduced to one per name would
    /// make every name a first version (<see cref="Of(CatalogueEntries, CataloguePass)"/> keeps them as they are).
    /// </summary>
    public static InternalCatalogue Of(IEnumerable<CatalogueEntry> entries, DateTimeOffset projectedAt) =>
        new(CatalogueEntries.MostRecentOf(entries), new CataloguePass(projectedAt, VersionComparisons.None));

    /// <summary>The same catalogue, of the same pass, each entry as <paramref name="changed"/> makes it (EP-001-S07).</summary>
    public InternalCatalogue WithEach(Func<CatalogueEntry, CatalogueEntry> changed) => new(Entries.Each(changed), pass);

    /// <summary>The catalogue of these entries, as this pass read them.</summary>
    public static InternalCatalogue Of(CatalogueEntries entries, CataloguePass pass) => new(entries, pass);
}
