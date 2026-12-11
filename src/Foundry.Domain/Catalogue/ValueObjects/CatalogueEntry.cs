using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>One API of the catalogue: the API served and its import, which gives its owner and its date (FR-101, FR-102).</summary>
public sealed record CatalogueEntry(ServedApi Api, ApiImport Import)
{
    internal ApiName Name() => Api.Name();

    internal ApiVersion Version() => Api.Version();

    internal ImportDate Imported() => Import.Date;

    internal ApiOwner Owner() => Import.Owner;

    internal bool IsServedWith(ApiProtocol protocol) => Api.Protocol == protocol;

    /// <summary>The order of the ordinal texts of the two versions: above zero when this one comes after.</summary>
    internal int OrdinalOrder(CatalogueEntry other) => Api.OrdinalOrder(other.Api);
}
