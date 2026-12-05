using System.Diagnostics.CodeAnalysis;

namespace Foundry.Application.Traffic;

/// <summary>
/// Port: the bounded queue between the reception of exports and the keeping of their exchanges (E2.1, §11
/// Scalabilité), first in first out, the spans it holds bounded by a <c>QueueCapacity</c>.
/// </summary>
[SuppressMessage("Naming", "CA1711", Justification = "A queue is what the business calls it (E2.1): the Java TrafficQueue port.")]
public interface ITrafficQueue
{
    /// <summary>Queues the export if the capacity admits it; whether it did.</summary>
    bool Offer(QueuedTraces traces);

    /// <summary>Takes the oldest export out of the queue; none when it is empty.</summary>
    QueuedTraces? Next();
}
