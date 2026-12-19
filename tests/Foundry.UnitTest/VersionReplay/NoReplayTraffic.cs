using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.VersionReplay;

/// <summary>No traffic of test observed: the replay writes its verified examples alone.</summary>
internal sealed class NoReplayTraffic : IReplayTraffic
{
    public ValueTask<ReplayTraffic> ObservedAsync(ApiIdentity inForce, ApiOwner owner, DateTimeOffset pass, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReplayTraffic.None);
}
