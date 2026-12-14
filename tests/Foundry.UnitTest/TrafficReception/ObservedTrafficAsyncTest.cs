using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>The async twins of the published query of Traffic observation answer what their sync members answer (E2.18, §11 Données).</summary>
public sealed class ObservedTrafficAsyncTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task EachAsyncTwinAnswersWhatItsSyncMemberAnswers()
    {
        var traffic = new InMemoryTraffic();
        traffic.Append(Payments, new ReceivedTraffic(InMemoryTraffic.Now, new Spans([]).Receive(BodyAttributes.Standard())));
        var observed = new TrafficObservations(traffic, traffic, traffic);
        var cancellation = TestContext.Current.CancellationToken;

        Assert.Equal(observed.List(Payments), await observed.ListAsync(Payments, cancellation));
        Assert.Equal(observed.ReceivedAfter(Payments, null), await observed.ReceivedAfterAsync(Payments, null, cancellation));
        Assert.Equal(observed.OldestKept(Payments), await observed.OldestKeptAsync(Payments, cancellation));
        Assert.Equal(observed.TeamSpaces(), await observed.TeamSpacesAsync(cancellation));
        Assert.Equal(observed.Window(Payments), await observed.WindowAsync(Payments, cancellation));
    }
}
