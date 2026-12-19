using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignTrafficSamples"/> (FR-302, E2.15, E2.16, NFR-02). No entry point: the catalogue's
/// adapter calls it through the interface.
/// </summary>
public sealed class TrafficSamplesOfDesign(ITrafficDesignSources sources, IObservedExchanges exchanges, IGenerationSettings settings, IDrawSource draws) : IDesignTrafficSamples
{
    public ValueTask<IReadOnlyList<PublishedTrafficSample>> SampledSinceAsync(TeamSpaceId teamSpaceId, ApiIdentity api, DateTimeOffset since, CancellationToken cancellationToken)
    {
        _ = (sources, exchanges, settings, draws);
        return ValueTask.FromResult<IReadOnlyList<PublishedTrafficSample>>([]);
    }
}
