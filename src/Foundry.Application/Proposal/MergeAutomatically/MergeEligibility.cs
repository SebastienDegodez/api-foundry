using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What keeps the pull request of a proposal from an automatic merge now (E4.3, E1.13, §11 Isolation), deny by default
/// and read again on every question: the team allows it (<c>autoMerge: true</c> while its rule of automatic acceptance
/// exists), the base repository is the team's own (its settings allow it and an administrator bound it to that team
/// alone: a common repository, or one bound to other teams too, never is), the proposal qualifies (approved, every item
/// accepted by the rule, no note), and the checks of E1.10 all pass on what it lets out, the secret check included.
/// </summary>
public sealed class MergeEligibility(
    ITeamAcceptanceRules rules,
    IDeliverySources deliveries,
    ITeamRepositoryReads reads,
    IRepositoryOwners owners)
{
    /// <summary>The first thing that keeps it from a merge; nothing when it qualifies.</summary>
    public MergeStopCause? HoldOf(DomainProposal proposal, TeamSpaceId teamSpace, RepositoryName repository)
    {
        if (!rules.Of(teamSpace).AllowsMerge())
        {
            return MergeStopCause.RuleOff;
        }

        return RepositoryHold(teamSpace, repository) ?? proposal.AutomaticMergeHold() ?? ChecksHold(proposal, teamSpace);
    }

    /// <summary>
    /// Not the team's own repository: its settings do not allow it, or no administrator bound it to the team; bound to
    /// other teams too: shared.
    /// </summary>
    private MergeStopCause? RepositoryHold(TeamSpaceId teamSpace, RepositoryName repository)
    {
        ApiOwner owner = owners.OwnerOf(repository);
        if (!reads.SettingsOf(teamSpace).Reaches(repository, () => reads.BoundTo(teamSpace)) || !owner.Admits(teamSpace))
        {
            return MergeStopCause.NotTeamRepository;
        }

        return owner.IsSolely(teamSpace) ? null : MergeStopCause.SharedRepository;
    }

    private MergeStopCause? ChecksHold(DomainProposal proposal, TeamSpaceId teamSpace)
    {
        bool passed = DeliveryGate.Check(proposal, deliveries.Filter, deliveries.Writer(teamSpace), deliveries.Checks).Results().All(result => result.Outcome() == CheckOutcome.Passed);
        return passed ? null : MergeStopCause.CheckFailed;
    }
}
