using System.Text.Json.Serialization;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>What the instance allows its personal tokens now, and the decisions that led there, the most recent first (A6.2).</summary>
public sealed record TokenPolicyJournalViewModel(TokenPolicyViewModel Policy, IReadOnlyList<TokenPolicyDecisionViewModel> Decisions, [property: JsonIgnore] SettingVersion Version);

/// <summary>One decision: who, when, and the policy it left.</summary>
public sealed record TokenPolicyDecisionViewModel(string Person, DateTimeOffset At, TokenPolicyViewModel Policy)
{
    internal static TokenPolicyDecisionViewModel Of(TokenPolicyDecision decision) =>
        new(decision.Trace.Person, decision.Trace.At, TokenPolicyViewModel.Of(decision.Policy));
}
