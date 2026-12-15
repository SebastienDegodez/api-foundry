using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IOperationTrafficGateway"/> (FR-103, FR-303, NFR-03, EP-001-S11): asks Test design's published
/// <see cref="IDesignOperationTraffic"/> for the window of traffic that ends at the pass, its duration that of the
/// staleness threshold of the instance. The composition of the two contexts lives here, never in a use case.
/// </summary>
internal sealed class TestDesignOperationTraffic(IDesignOperationTraffic count, StalenessThreshold threshold) : IOperationTrafficGateway
{
    public async ValueTask<IReadOnlyList<ObservedApiTraffic>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        [
            .. (await count.CountSinceAsync(threshold.StartOfWindowEndingAt(pass), cancellationToken)).Select(api => new ObservedApiTraffic(api.Api,
            [
                .. api.Operations.Select(operation => new ObservedOperationTraffic(
                    operation.Operation, operation.Calls, [.. operation.Fields.Select(field => new ObservedFieldTraffic(field.Field, field.Calls))])
                {
                    Callers = [.. operation.Callers.Select(caller => new ObservedCallerTraffic(caller.Caller, caller.Calls))],
                }),
            ])),
        ];
}
