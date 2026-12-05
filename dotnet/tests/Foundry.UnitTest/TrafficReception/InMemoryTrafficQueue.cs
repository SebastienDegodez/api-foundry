using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>
/// In-memory double of the queue between reception and keeping: first in first out, admitted by the domain's
/// <see cref="QueueCapacity"/>, as the replica's queue of the infrastructure (Java: InMemoryTrafficQueue).
/// </summary>
internal sealed class InMemoryTrafficQueue(QueueCapacity capacity) : ITrafficQueue
{
    /// <summary>The capacity of the scenarios that set none: the replica's default.</summary>
    public static readonly QueueCapacity Capacity = new(new SpanCount(4_096));

    private readonly Queue<QueuedTraces> queued = new();
    private QueuedSpans spans = QueuedSpans.None();

    public bool Offer(QueuedTraces traces)
    {
        if (!capacity.Admits(spans, traces.TeamSpaceId, traces.Spans.Count()))
        {
            return false;
        }

        queued.Enqueue(traces);
        spans = spans.With(traces.TeamSpaceId, traces.Spans.Count());
        return true;
    }

    public QueuedTraces? Next()
    {
        if (!queued.TryDequeue(out var oldest))
        {
            return null;
        }

        spans = spans.Without(oldest.TeamSpaceId, oldest.Spans.Count());
        return oldest;
    }

    /// <summary>The spans queued in all.</summary>
    public SpanCount All() => spans.All();

    public SpanCount Of(TeamSpaceId teamSpaceId) => spans.Of(teamSpaceId);
}
