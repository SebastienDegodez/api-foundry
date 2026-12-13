using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IOperationTrafficGateway"/> (FR-103, NFR-03, EP-001-S11): asks Test design's published
/// <see cref="CountOperationTrafficUseCase"/> for the window of traffic that ends at the pass, its duration that of the
/// staleness threshold of the instance. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class TestDesignOperationTraffic(CountOperationTrafficUseCase count, StalenessThreshold threshold) : IOperationTrafficGateway
{
    public IReadOnlyList<ObservedApiTraffic> CountedUntil(DateTimeOffset pass) =>
    [
        .. count.Handle(new CountOperationTrafficQuery(threshold.StartOfWindowEndingAt(pass))).Select(api => new ObservedApiTraffic(api.Api,
        [
            .. api.Operations.Select(operation => new ObservedOperationTraffic(
                operation.Operation, operation.Calls, [.. operation.Fields.Select(field => new ObservedFieldTraffic(field.Field, field.Calls))])),
        ])),
    ];
}
