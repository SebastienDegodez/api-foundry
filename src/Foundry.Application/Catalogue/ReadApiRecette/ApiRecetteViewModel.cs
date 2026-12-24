using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The recette address of an API as its page shows it and as <c>foundry call --target recette</c> reads it (FR-502): the
/// address in force, none when its owner team declared none, the owner team the caller manages the API for, who may change it (none
/// for anyone else), the former owner team whose address is no longer in force until the new one declares it (none
/// otherwise), and the decisions, the most recent first.
/// </summary>
public sealed record ApiRecetteViewModel(string? Address, string? Team, string? Lapsed, IReadOnlyList<RecetteDecisionViewModel> Decisions)
{
    /// <summary>The owner team the caller belongs to without the right « API: Manage »; none when they have it, or belong to no owner team.</summary>
    public string? MissingRightIn { get; init; }
}

/// <summary>One decision on the recette address: who, for which team, when, the address replaced and the new one, each none when there is none.</summary>
public sealed record RecetteDecisionViewModel(string Person, string Team, DateTimeOffset At, string? From, string? To)
{
    internal static RecetteDecisionViewModel Of(RecetteDecision decision) => new(
        decision.Trace.By.Person, decision.Trace.By.Team.Value, decision.Trace.At, decision.Change.From?.Value, decision.Change.To?.Value);
}
