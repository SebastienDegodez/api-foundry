namespace Foundry.Domain.Catalogue;

/// <summary>
/// The internal view of the catalogue (FR-101, FR-102): its entries (<see cref="CatalogueEntries"/>, one per API name)
/// and the date of the pass of the projection that read them.
/// </summary>
public sealed class InternalCatalogue
{
    private InternalCatalogue(CatalogueEntries entries, DateTimeOffset projectedAt)
    {
        Entries = entries;
        ProjectedAt = projectedAt;
    }

    public CatalogueEntries Entries { get; }

    public DateTimeOffset ProjectedAt { get; }

    /// <summary>The verification of this catalogue, its pass, as seen at <paramref name="now"/>.</summary>
    public CatalogueVerification VerificationAt(DateTimeOffset now) => CatalogueVerification.Of(ProjectedAt, now);

    /// <summary>The state of the audit this catalogue keeps for the API of the same name as the entry (FR-102).</summary>
    public CatalogueAudit AuditOf(CatalogueEntry entry) => Entries.AuditOf(entry);

    /// <summary>The catalogue of these imported APIs, as the pass made at <paramref name="projectedAt"/> read them.</summary>
    public static InternalCatalogue Of(IEnumerable<CatalogueEntry> entries, DateTimeOffset projectedAt) =>
        new(CatalogueEntries.MostRecentOf(entries), projectedAt);
}
