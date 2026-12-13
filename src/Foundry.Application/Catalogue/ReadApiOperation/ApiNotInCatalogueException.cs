using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Refusal: the catalogue the last pass kept holds no API of that name (FR-103).</summary>
public sealed class ApiNotInCatalogueException(ApiName api) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ApiNotInCatalogue";

    public ApiName Api { get; } = api;
}
