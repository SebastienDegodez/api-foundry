using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The replica's queue between reception and keeping (E2.1, §11 Scalabilité): first in first out, admitted by its
/// capacity, its spans counted back out. Java: InMemoryTrafficQueueTest.
/// </summary>
public sealed class InMemoryTrafficQueueTest
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly InMemoryTrafficQueue queue = new(new QueueCapacity(new SpanCount(10)));

    [Fact]
    public void Gives_the_exports_back_in_the_order_they_were_queued_and_counts_their_spans_out()
    {
        var first = Traces(Payments, 3);
        var second = Traces(Claims, 4);

        Assert.True(queue.Offer(first));
        Assert.True(queue.Offer(second));
        Assert.Equal(new SpanCount(7), queue.Queued().All());

        Assert.Same(first, queue.Next());
        Assert.Equal(new SpanCount(4), queue.Queued().All());
        Assert.Same(second, queue.Next());
        Assert.Null(queue.Next());
        Assert.True(queue.Queued().All().IsNone);
    }

    [Fact]
    public void Refuses_an_export_its_capacity_does_not_admit_and_keeps_nothing_of_it()
    {
        Assert.True(queue.Offer(Traces(Payments, 5)));
        Assert.True(queue.Offer(Traces(Claims, 5)));

        Assert.False(queue.Offer(Traces(Claims, 1)));
        Assert.Equal(new SpanCount(10), queue.Queued().All());
    }

    private static QueuedTraces Traces(TeamSpaceId teamSpaceId, int spans) =>
        new(teamSpaceId, new Spans(Enumerable.Repeat(
            new Span(SpanKind.Server, new SpanAttributes(new Dictionary<string, string> { ["url.path"] = "/" })), spans)));
}
