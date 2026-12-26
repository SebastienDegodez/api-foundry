using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>The APIs an administrator may assign, those without owner first, then each by name; and the decisions, the most recent first (A4.1).</summary>
public sealed record ApiAssignmentsViewModel(IReadOnlyList<AssignableApiViewModel> Apis, IReadOnlyList<ApiAssignmentDecisionViewModel> Decisions)
{
    internal static ApiAssignmentsViewModel Of(ApiAssignments journal, IReadOnlyList<AssignableApi> known, IReadOnlyList<GoneApi> gone, IReadOnlySet<ApiName> hidden)
    {
        var assigned = journal.InForce();
        var held = known.Select(one => AssignableApiViewModel.Of(one, assigned)).ToList();
        return new(
            [.. held.Concat(gone.Select(one => AssignableApiViewModel.Of(one, assigned.SpaceOf(one.Api)!))).OrderBy(one => one.Ownerless ? 0 : 1).ThenBy(one => one.Api, StringComparer.Ordinal)],
            [.. journal.Journal().Where(decision => !hidden.Contains(decision.Change.Subject.Api)).Select(ApiAssignmentDecisionViewModel.Of)]);
    }
}

/// <summary>
/// An API: its version in the catalogue, none when it is assigned but the catalogue holds it no more; the team spaces that own it, none
/// for one without owner (<paramref name="Ownerless"/>) or whose owner cannot be told; the space it is assigned to, none when its
/// repositories tell its owner; and the partner companies it is open to.
/// </summary>
public sealed record AssignableApiViewModel(
    string Api, string? Version, IReadOnlyList<string> Teams, bool Ownerless, string? AssignedTo, IReadOnlyList<ApiPartnerViewModel> Partners)
{
    /// <summary>Whether its assignment alone gives it an owner: withdrawn, no partner reads it any more (A4.2).</summary>
    public bool OwnerlessOnceWithdrawn { get; init; }

    internal static AssignableApiViewModel Of(AssignableApi one, AssignedApis assigned) => new(
        one.Api.Name.Value, one.Api.Version.Value, [.. one.Owner.Teams.Select(team => team.Value)], one.Owner.IsCommon(), assigned.SpaceOf(one.Api.Name)?.Value,
        Told(one.Partners))
    {
        OwnerlessOnceWithdrawn = one.OwnerlessOnceWithdrawn,
    };

    internal static AssignableApiViewModel Of(GoneApi one, TeamSpaceId space) => new(one.Api.Value, null, [space.Value], false, space.Value, Told(one.Partners));

    private static IReadOnlyList<ApiPartnerViewModel> Told(IReadOnlyList<NamedPartner> partners) =>
        [.. partners.Select(partner => new ApiPartnerViewModel(partner.Company.Value, partner.Name))];
}

/// <summary>A partner company an API is open to: its slug, which a confirmation gives back, and its name.</summary>
public sealed record ApiPartnerViewModel(string Company, string Name);

/// <summary>One decision: who, when, which API and which team space, and whether it assigned the API to it or withdrew it from it.</summary>
public sealed record ApiAssignmentDecisionViewModel(string Person, DateTimeOffset At, string Api, string Space, bool Assigned)
{
    internal static ApiAssignmentDecisionViewModel Of(ApiAssignmentDecision decision)
    {
        var ((step, (api, space)), (person, at)) = decision;
        return new(person, at, api.Value, space.Value, step == ApiAssignmentStep.Assignment);
    }
}

/// <summary>An API assigned that the catalogue holds no more, and the companies it is still open to.</summary>
internal sealed record GoneApi(ApiName Api, IReadOnlyList<NamedPartner> Partners);
