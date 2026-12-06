using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// The queue between the reception of exports and the keeping of their exchanges, in the replica's memory (E2.1, §11
/// Scalabilité): first in first out, an export admitted by the <see cref="QueueCapacity"/>
/// (<c>foundry.traffic.queue-spans</c>, 4 096 spans by default, one team space at most half); safe for the receiver's
/// threads (one lock, where the Java methods were <c>synchronized</c>).
/// </summary>
[SuppressMessage("Naming", "CA1711", Justification = "A queue is what the business calls it (E2.1): the Java InMemoryTrafficQueue.")]
public sealed class InMemoryTrafficQueue(QueueCapacity capacity) : ITrafficQueue
{
    private readonly Lock gate = new();
    private readonly Queue<QueuedTraces> queued = new();
    private QueuedSpans spans = QueuedSpans.None();

    public bool Offer(QueuedTraces traces)
    {
        lock (gate)
        {
            if (!capacity.Admits(spans, traces.TeamSpaceId, traces.Spans.Count()))
            {
                return false;
            }

            queued.Enqueue(traces);
            spans = spans.With(traces.TeamSpaceId, traces.Spans.Count());
            return true;
        }
    }

    public QueuedTraces? Next()
    {
        lock (gate)
        {
            if (!queued.TryDequeue(out var oldest))
            {
                return null;
            }

            spans = spans.Without(oldest.TeamSpaceId, oldest.Spans.Count());
            return oldest;
        }
    }

    /// <summary>The spans queued now, for the tests and the receiver's log.</summary>
    internal QueuedSpans Queued()
    {
        lock (gate)
        {
            return spans;
        }
    }
}
