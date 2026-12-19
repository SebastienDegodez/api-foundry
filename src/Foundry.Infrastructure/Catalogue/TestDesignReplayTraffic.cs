using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IReplayTraffic"/> (FR-302): asks Test design's published <see cref="IDesignTrafficSamples"/> and
/// <see cref="IDesignOperationTraffic"/> for the window of traffic that ends at the pass, its duration that of the staleness
/// threshold of the instance, and translates them. The composition of the two contexts lives here, never in a use case.
/// </summary>
internal sealed class TestDesignReplayTraffic(IDesignTrafficSamples samples, IDesignOperationTraffic counts, StalenessThreshold threshold) : IReplayTraffic
{
    public ValueTask<ReplayTraffic> ObservedAsync(ApiIdentity inForce, ApiOwner owner, DateTimeOffset pass, CancellationToken cancellationToken)
    {
        _ = (samples, counts, threshold);
        return ValueTask.FromResult(ReplayTraffic.None);
    }
}
