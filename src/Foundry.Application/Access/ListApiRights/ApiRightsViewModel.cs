using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// The rights on single APIs of a team space as the Administration shows them: the APIs one may be given on, those in force
/// by API, then the decisions, the most recent first.
/// </summary>
public sealed record ApiRightsViewModel(string Space, IReadOnlyList<string> Apis, IReadOnlyList<GivenApiRightViewModel> Given, IReadOnlyList<ApiRightDecisionViewModel> Decisions)
{
    internal static ApiRightsViewModel Of(IEnumerable<ApiName> apis, ApiRights rights) =>
        new(rights.Space.Value, [.. apis.Select(api => api.Value)], [.. rights.InForce().Select(GivenApiRightViewModel.Of)], [.. rights.Journal().Select(ApiRightDecisionViewModel.Of)]);
}

/// <summary>A right in force on an API: the group, by its name, or the person, by their address, who gave it and when.</summary>
public sealed record GivenApiRightViewModel(RoleHolderKind Kind, string Name, string Api, ApiRight Right, string Person, DateTimeOffset At)
{
    internal static GivenApiRightViewModel Of(ApiRightDecision given)
    {
        var ((holder, api), right) = given.Change;
        return new(RoleHolderKinds.Of(holder), holder.Value, api.Value, right.To!.Value, given.Trace.Person, given.Trace.At);
    }
}

/// <summary>One decision: who, when, about whom and which API, the right replaced and the new one, none for no right.</summary>
public sealed record ApiRightDecisionViewModel(string Person, DateTimeOffset At, RoleHolderKind Kind, string Name, string Api, ApiRight? From, ApiRight? To)
{
    internal static ApiRightDecisionViewModel Of(ApiRightDecision decision)
    {
        var ((holder, api), right) = decision.Change;
        return new(decision.Trace.Person, decision.Trace.At, RoleHolderKinds.Of(holder), holder.Value, api.Value, right.From, right.To);
    }
}
