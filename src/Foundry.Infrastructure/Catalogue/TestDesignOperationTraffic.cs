using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IOperationTrafficGateway"/> (FR-103, FR-303, NFR-03, EP-001-S11): asks Test design's published
/// <see cref="IDesignOperationTraffic"/> for the window of traffic that ends at the pass, its duration that of the
/// staleness threshold of the instance. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class TestDesignOperationTraffic(IDesignOperationTraffic count, StalenessThreshold threshold) : IOperationTrafficGateway
{
    public IReadOnlyList<ObservedApiTraffic> CountedUntil(DateTimeOffset pass) =>
    [
        .. count.CountSince(threshold.StartOfWindowEndingAt(pass)).Select(api => new ObservedApiTraffic(api.Api,
        [
            .. api.Operations.Select(operation => new ObservedOperationTraffic(
                operation.Operation, operation.Calls, [.. operation.Fields.Select(field => new ObservedFieldTraffic(field.Field, field.Calls))])
            {
                Callers = [.. operation.Callers.Select(caller => new ObservedCallerTraffic(caller.Caller, caller.Calls))],
            }),
        ])),
    ];

    /// <summary>Pure translation of the published query, which answers in the thread of the caller: nothing is awaited here.</summary>
    public ValueTask<IReadOnlyList<ObservedApiTraffic>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        ValueTask.FromResult(CountedUntil(pass));
}
