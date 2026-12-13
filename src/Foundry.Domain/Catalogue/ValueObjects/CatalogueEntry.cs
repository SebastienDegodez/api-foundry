using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One API of the catalogue: the API served and its dated facts, its import, which gives its owner and its date, the
/// state of its audit and its contract / traffic divergences (FR-101, FR-102, EP-001-S10).
/// </summary>
public sealed record CatalogueEntry(ServedApi Api, ApiFacts Facts)
{
    /// <summary>An API of the catalogue as Microcks imported it, never audited yet.</summary>
    public CatalogueEntry(ServedApi api, ApiImport import)
        : this(api, new ApiFacts(import, ApiFindings.None))
    {
    }

    public ApiImport Import => Facts.Import;

    public CatalogueAudit Audit => Facts.Audit;

    public TrafficDivergences Divergences => Facts.Divergences;

    /// <summary>The same API with this state of its audit.</summary>
    public CatalogueEntry AuditedAs(CatalogueAudit audit) => this with { Facts = Facts.AuditedAs(audit) };

    /// <summary>The same API with these contract / traffic divergences.</summary>
    public CatalogueEntry ObservedAs(TrafficDivergences divergences) => this with { Facts = Facts.ObservedAs(divergences) };

    internal ApiName Name() => Api.Name();

    internal ApiVersion Version() => Api.Version();

    internal ImportDate Imported() => Facts.Imported();

    internal ApiOwner Owner() => Facts.Owner();

    /// <summary>Whether this entry and the other are the same API of the catalogue: the same name, whatever the version.</summary>
    internal bool IsTheSameApiAs(CatalogueEntry other) => Name() == other.Name();

    internal bool IsServedWith(ApiProtocol protocol) => Api.Protocol == protocol;

    internal bool HasUnacceptedDivergences() => Divergences.HasUnaccepted();

    /// <summary>The order of the ordinal texts of the two versions: above zero when this one comes after.</summary>
    internal int OrdinalOrder(CatalogueEntry other) => Api.OrdinalOrder(other.Api);
}
