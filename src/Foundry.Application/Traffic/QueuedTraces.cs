using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// One export read and queued, not kept yet: its team space and its spans (E2.1, §11 Scalabilité). Two exports are two
/// entries of the queue, even when they hold the same spans: it is equal only to itself.
/// </summary>
public sealed class QueuedTraces(TeamSpaceId teamSpaceId, Spans spans)
{
    public TeamSpaceId TeamSpaceId { get; } = teamSpaceId;

    public Spans Spans { get; } = spans;
}
