using Foundry.Api.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The clean stop of the OTLP receiver (FR-102, FR-103). A host stops its services twice at once: the test factory stops
/// it, and the entry point, woken by that stop, stops it again. The receiver stops once, and a second stop returns with
/// the first, once the last counts are written: whoever stopped the host may then remove the folder of the counts.
/// </summary>
public sealed class OtlpReceiverStopTest
{
    private static readonly TeamSpaceId OrdersTeam = new("orders-team");

    [Fact]
    public async Task A_second_stop_returns_with_the_first_once_the_last_counts_are_written()
    {
        var token = TestContext.Current.CancellationToken;
        await using var host = new TrafficSourcesHost();
        host.Export(OrdersTeam.Value, "orders-service", TrafficCall.Get("/orders/42", "{\"id\":42}"));
        var receiver = host.Services.GetRequiredService<OtlpReceiver>();

        var first = receiver.StopAsync(token);
        var second = receiver.StopAsync(token);
        await second;

        Assert.Same(first, second);
        Assert.Single(host.Services.GetRequiredService<IReplicaTrafficCountsRepository>().AllIn(OrdersTeam));
    }
}
