using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// How many spans the queue between the reception of exports and the keeping of their exchanges holds at most (E2.1,
/// §11 Scalabilité): beyond, the sender is told to retry later.
/// </summary>
public sealed record QueueCapacity(SpanCount Spans)
{
    /// <summary>
    /// Whether an export of these spans enters the queue for this team space. An empty queue takes any one export, however
    /// large, so that no export waits forever; otherwise its spans must fit under the capacity with all those queued, and
    /// under half of it with those its team space queued, its first export too, so that one team cannot keep the others
    /// out (§11 Isolation).
    /// </summary>
    public bool Admits(QueuedSpans queued, TeamSpaceId teamSpaceId, SpanCount arriving) =>
        queued.All().IsNone
        || (queued.All().Plus(arriving).Within(Spans) && queued.Of(teamSpaceId).Plus(arriving).Within(Spans.Half()));
}
