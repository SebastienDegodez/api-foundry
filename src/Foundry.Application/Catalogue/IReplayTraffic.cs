using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="PrepareVersionReplaysUseCase"/> (FR-302, NFR-02): the traffic of test of the version in force of
/// an API over the staleness window that ends at the pass: the calls of each operation every replica counted, and the
/// samples of its equivalence classes (<c>traffic.dedup v1</c>), each value the sender masked replaced by a synthetic
/// value of the same format; a sample that still holds a masked value is never given. Its adapter reads Test design's
/// published API: the catalogue reads no traffic itself.
/// </summary>
public interface IReplayTraffic
{
    /// <summary>
    /// The traffic of this version in force, read for its owner, over the window that ends at <paramref name="pass"/>.
    /// </summary>
    ValueTask<ReplayTraffic> ObservedAsync(ApiIdentity inForce, ApiOwner owner, DateTimeOffset pass, CancellationToken cancellationToken);
}
