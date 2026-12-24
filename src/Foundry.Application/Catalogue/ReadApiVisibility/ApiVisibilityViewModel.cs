using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The visibility of an API as its page shows it (A5.2, principle 7): the level in force, the owner team of the caller that
/// may change it (none when the caller manages it for none), and the decisions that chose it, the most recent first.
/// </summary>
public sealed record ApiVisibilityViewModel(ApiVisibility Visibility, string? Team, IReadOnlyList<VisibilityDecisionViewModel> Decisions)
{
    /// <summary>The owner team the caller belongs to without the right « API: Manage »; none when they have it, or belong to no owner team.</summary>
    public string? MissingRightIn { get; init; }
}

/// <summary>One decision on the visibility: who, for which team, when, the visibility replaced and the new one.</summary>
public sealed record VisibilityDecisionViewModel(string Person, string Team, DateTimeOffset At, ApiVisibility From, ApiVisibility To)
{
    internal static VisibilityDecisionViewModel Of(VisibilityDecision decision) => new(
        decision.Trace.By.Person, decision.Trace.By.Team.Value, decision.Trace.At, decision.Change.From, decision.Change.To);
}
