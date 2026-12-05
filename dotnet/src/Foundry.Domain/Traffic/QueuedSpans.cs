using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The spans a queue holds, per team space (E2.1, §11 Scalabilité): a first-class collection that never changes, each
/// change giving another.
/// </summary>
public sealed class QueuedSpans
{
    private readonly Dictionary<TeamSpaceId, SpanCount> held;

    private QueuedSpans(Dictionary<TeamSpaceId, SpanCount> held)
    {
        this.held = held;
    }

    public static QueuedSpans None() => new([]);

    /// <summary>The spans queued for all team spaces.</summary>
    public SpanCount All() => held.Values.Aggregate(SpanCount.None(), (sum, spans) => sum.Plus(spans));

    /// <summary>The spans queued for this team space.</summary>
    public SpanCount Of(TeamSpaceId teamSpaceId) => held.GetValueOrDefault(teamSpaceId) ?? SpanCount.None();

    /// <summary>These, and the spans of an export of this team space queued.</summary>
    public QueuedSpans With(TeamSpaceId teamSpaceId, SpanCount spans) => Changed(teamSpaceId, Of(teamSpaceId).Plus(spans));

    /// <summary>These, without the spans of an export of this team space taken out.</summary>
    public QueuedSpans Without(TeamSpaceId teamSpaceId, SpanCount spans) => Changed(teamSpaceId, Of(teamSpaceId).Minus(spans));

    private QueuedSpans Changed(TeamSpaceId teamSpaceId, SpanCount spans) =>
        new(held.Where(entry => !entry.Key.Equals(teamSpaceId))
            .Append(KeyValuePair.Create(teamSpaceId, spans))
            .Where(entry => !entry.Value.IsNone)
            .ToDictionary());
}
