using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.TrafficCounts;

namespace Foundry.UnitTest.Traffic;

/// <summary>The default members of <see cref="IExchangeLog"/>, for an adapter that keeps only the sync ones.</summary>
public sealed class ExchangeLogDefaultsTest
{
    [Fact]
    public async Task The_async_complete_since_defaults_to_the_sync_answer()
    {
#pragma warning disable CA1859 // The interface type is the point: its default member is under test.
        IExchangeLog log = new ReplicaTraffic(TimeProvider.System);
#pragma warning restore CA1859

        Assert.Null(await log.CompleteSinceAsync(new TeamSpaceId("payments-team"), TestContext.Current.CancellationToken));
    }
}
