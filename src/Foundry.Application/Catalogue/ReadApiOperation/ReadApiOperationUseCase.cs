// Skeleton of the red acceptance tests (EP-001-S04): DELIVER gives it its behaviour and removes this pragma.
#pragma warning disable CS9113, CA1822
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiOperationQuery"/> (FR-103, FR-105, NFR-03): the page of an API and of one of its operations,
/// read in what the last pass of the projection kept (<see cref="ICatalogueStoreGateway"/>,
/// <see cref="IApiOperationsStoreGateway"/>), never in Microcks; the address of its mock formed from the address of Microcks
/// as the browser reaches it, dated by the last pass and stale beyond the threshold of the instance.
/// </summary>
public sealed class ReadApiOperationUseCase(
    ICatalogueStoreGateway catalogue,
    IApiOperationsStoreGateway operations,
    StalenessThreshold threshold,
    Uri? mocks,
    TimeProvider clock)
{
    public ApiOperationViewModel Handle(ReadApiOperationQuery query) =>
        new(ApiIdentity.Of(string.Empty, string.Empty), ApiOwner.Unknown(), null, null, false, [], null);
}
