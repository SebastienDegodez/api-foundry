using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ITrafficDivergencesGateway"/> (FR-102, NFR-03, EP-001-S10): asks Test design's published
/// <see cref="CountApiDivergencesUseCase"/> for the window of traffic that ends at the pass, its duration that of the
/// staleness threshold of the instance. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class TestDesignTrafficDivergences(CountApiDivergencesUseCase count, StalenessThreshold threshold) : ITrafficDivergencesGateway
{
    public IReadOnlyList<CountedApiDivergences> CountedUntil(DateTimeOffset pass) =>
    [
        .. count.Handle(new CountApiDivergencesQuery(threshold.StartOfWindowEndingAt(pass)))
            .Select(counted => new CountedApiDivergences(counted.Api, counted.Breaking, counted.NonBreaking, counted.Accepted, counted.LastHour)),
    ];
}
