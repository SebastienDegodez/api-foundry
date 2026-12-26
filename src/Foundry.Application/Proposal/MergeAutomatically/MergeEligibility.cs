using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// What keeps the pull request of a proposal from an automatic merge now (E4.3, E1.13, §11 Isolation), deny by default
/// and read again on every question: the team allows it (<c>autoMerge: true</c> while its rule of automatic acceptance
/// exists), the base repository is the team's own (its settings allow it and an administrator bound it to that team
/// alone: a common repository, or one bound to other teams too, never is), its API is not assigned to another team (A4.1) and still has an owner (A4.2), the proposal qualifies (approved, every item
/// accepted by the rule, no note), and the checks of E1.10 all pass on what it lets out, the secret check included.
/// The reads come through <see cref="IMergeSources"/>, awaited by <see cref="MergeAutomaticallyUseCase"/>, in the order
/// of these questions and no further than the first that holds; this static decides from what was read.
/// </summary>
internal static class MergeEligibility
{
    /// <summary>The rule of the team is off.</summary>
    public static MergeStopCause? RuleHold(bool allowsMerge) => allowsMerge ? null : MergeStopCause.RuleOff;

    /// <summary>
    /// Not the team's own repository: its settings do not allow it, or no administrator bound it to the team; bound to
    /// other teams too: shared.
    /// </summary>
    public static MergeStopCause? RepositoryHold(ApiOwner owner, bool reaches, TeamSpaceId teamSpace)
    {
        if (!reaches || !owner.Admits(teamSpace))
        {
            return MergeStopCause.NotTeamRepository;
        }

        return owner.IsSolely(teamSpace) ? null : MergeStopCause.SharedRepository;
    }

    /// <summary>An administrator assigned the API of the proposal to another team since (A4.1), or no team owns it any more (A4.2).</summary>
    public static MergeStopCause? ApiHold(AssignedApis assigned, IReadOnlySet<ApiName> unowned, ApiName api, TeamSpaceId teamSpace) =>
        assigned.LeaveTo(teamSpace, api) && !unowned.Contains(api) ? null : MergeStopCause.NotTeamApi;

    /// <summary>A check of E1.10 found something on what the proposal lets out.</summary>
    public static MergeStopCause? ChecksHold(CheckReport report)
    {
        return report.Results().All(result => result.Outcome() == CheckOutcome.Passed) ? null : MergeStopCause.CheckFailed;
    }
}
