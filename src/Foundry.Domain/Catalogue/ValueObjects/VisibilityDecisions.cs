using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the visibility of an API (A5.2, principle 7), first-class collection: its decisions in the order they were recorded; the last
/// one is the visibility in force, <see cref="ApiVisibility.Internal"/> before the first.
/// </summary>
public sealed class VisibilityDecisions : IEnumerable<VisibilityDecision>
{
    private readonly IReadOnlyList<VisibilityDecision> decisions;

    private VisibilityDecisions(IEnumerable<VisibilityDecision> decisions)
    {
        this.decisions = [.. decisions];
    }

    /// <summary>Before the first decision.</summary>
    public static VisibilityDecisions None { get; } = new([]);

    /// <summary>These decisions, in the order they were recorded.</summary>
    public static VisibilityDecisions Of(IEnumerable<VisibilityDecision> decisions) => new(decisions);

    /// <summary>The visibility in force: the one of the last decision, internal before the first.</summary>
    public ApiVisibility Current => decisions.Count == 0 ? ApiVisibility.Internal : decisions[^1].Visibility;

    /// <summary>The decision that gives the API <paramref name="visibility"/>; none when it is already the visibility in force.</summary>
    public VisibilityDecision? Decide(ApiVisibility visibility, VisibilityTrace trace) =>
        visibility == Current ? null : new VisibilityDecision(new VisibilityChange(Current, visibility), trace);

    public IEnumerator<VisibilityDecision> GetEnumerator() => decisions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
