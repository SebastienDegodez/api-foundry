using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>One API of the catalogue: the API served and its import, which gives its owner and its date (FR-101, FR-102).</summary>
public sealed record CatalogueEntry(ServedApi Api, ApiImport Import)
{
    internal ApiName Name() => Api.Name();

    internal ApiVersion Version() => Api.Version();

    internal ImportDate Imported() => Import.Date;
}
