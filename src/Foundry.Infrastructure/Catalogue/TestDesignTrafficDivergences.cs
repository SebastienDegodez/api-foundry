using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ITrafficDivergencesGateway"/> (FR-102, NFR-03, EP-001-S10): asks Test design's published
/// <see cref="IDesignApiDivergenceCounts"/> for the window of traffic that ends at the pass, its duration that of the
/// staleness threshold of the instance, and translates each count into Catalogue's own record. The composition of the two
/// contexts lives here, never in a use case.
/// </summary>
internal sealed class TestDesignTrafficDivergences(IDesignApiDivergenceCounts counts, StalenessThreshold threshold) : ITrafficDivergencesGateway
{
    public IReadOnlyList<CountedApiDivergences> CountedUntil(DateTimeOffset pass) =>
    [
        .. counts.CountSince(threshold.StartOfWindowEndingAt(pass))
            .Select(counted => new CountedApiDivergences(counted.Api, counted.Breaking, counted.NonBreaking, counted.Accepted, counted.LastHour)),
    ];

    /// <summary>Pure: the published query is read in memory, nothing is awaited.</summary>
    public ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        ValueTask.FromResult(CountedUntil(pass));
}
