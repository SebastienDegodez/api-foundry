using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ITrafficDivergencesGateway"/> (FR-102, NFR-03, EP-001-S10): asks Test design's published
/// <see cref="IDesignApiDivergenceCounts"/> for the window of traffic that ends at the pass, its duration that of the
/// staleness threshold of the instance, and translates each count, and those of each operation (EP-001-S24), into Catalogue's own record. The composition of the two
/// contexts lives here, never in a use case.
/// </summary>
internal sealed class TestDesignTrafficDivergences(IDesignApiDivergenceCounts counts, StalenessThreshold threshold) : ITrafficDivergencesGateway
{
    public async ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        (await ReadUntilAsync(pass, cancellationToken)).Apis;

    public async ValueTask<CountedDivergences> ReadUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken)
    {
        var read = await counts.ReadSinceAsync(threshold.StartOfWindowEndingAt(pass), cancellationToken);
        return new(
        [
            .. read.Apis
                .Select(counted => new CountedApiDivergences(counted.Api, counted.Breaking, counted.NonBreaking, counted.Accepted, counted.LastHour)
                {
                    Operations = OperationDivergences.Of(counted.Operations.Select(operation =>
                        new OperationDivergence(operation.Operation, new DivergenceCounts(operation.Breaking, operation.NonBreaking, operation.Accepted)))),
                    Unaccepted = [.. counted.Unaccepted.Select(seen => new SeenApiDivergence(seen.Operation, seen.Rule, seen.Part, seen.Field, seen.SeenAt))],
                }),
        ], read.Whole);
    }
}
