using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (FR-302, E2.15, E2.16, NFR-02): the samples of the equivalence classes of the
/// calls a team space received of an API since a moment, one per class with the calls of its class
/// (<c>traffic.dedup v1</c>), each body value the sender masked replaced by the value the chain of PRD §9 gives it; a sample
/// that still holds a masked value is left out. Implemented by <see cref="TrafficSamplesOfDesign"/>.
/// </summary>
public interface IDesignTrafficSamples
{
    ValueTask<IReadOnlyList<PublishedTrafficSample>> SampledSinceAsync(TeamSpaceId teamSpaceId, ApiIdentity api, DateTimeOffset since, CancellationToken cancellationToken);
}
