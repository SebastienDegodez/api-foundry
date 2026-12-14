using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>The published query of Traffic observation answers, without blocking, what the team space kept and the window it covers (E2.18, §11 Données).</summary>
public sealed class ObservedTrafficAsyncTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    [Fact]
    public async Task EachMemberAnswersWhatTheTeamSpaceKept()
    {
        var traffic = new InMemoryTraffic();
        traffic.Append(Payments, new ReceivedTraffic(InMemoryTraffic.Now, new Spans([]).Receive(BodyAttributes.Standard())));
        var observed = new TrafficObservations(traffic, traffic, traffic);
        var cancellation = TestContext.Current.CancellationToken;

        Assert.Empty(await observed.ListAsync(Payments, cancellation));
        Assert.Empty(await observed.ReceivedAfterAsync(Payments, null, cancellation));
        Assert.Equal(InMemoryTraffic.Now.AddDays(-7), await observed.OldestKeptAsync(Payments, cancellation));
        Assert.Equal([Payments], await observed.TeamSpacesAsync(cancellation));
        Assert.Equal(TimeSpan.Zero, (await observed.WindowAsync(Payments, cancellation)).Observed);
    }
}
