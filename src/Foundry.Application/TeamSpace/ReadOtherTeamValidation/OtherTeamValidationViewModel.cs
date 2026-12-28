using System.Text.Json.Serialization;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Whether another team may validate a claim now, and the decisions that led there, the most recent first (A4.7).</summary>
public sealed record OtherTeamValidationViewModel(bool Active, IReadOnlyList<OtherTeamValidationDecisionViewModel> Decisions, [property: JsonIgnore] SettingVersion Version);

/// <summary>One decision: who, when, and whether it left the validation by another team active.</summary>
public sealed record OtherTeamValidationDecisionViewModel(string Person, DateTimeOffset At, bool Active)
{
    internal static OtherTeamValidationDecisionViewModel Of(OtherTeamValidationDecision decision) => new(decision.Trace.Person, decision.Trace.At, decision.Active);
}
