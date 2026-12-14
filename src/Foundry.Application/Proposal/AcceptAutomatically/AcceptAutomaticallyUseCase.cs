using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptAutomaticallyCommand"/> (E4.3, E1.13): only for a team space whose <c>config.yaml</c> allows
/// it with a valid threshold (deny by default), and only when the checks of E1.10 find nothing, neither failed nor
/// flagged, on what the proposal would let out, so never with a secret; the checks are read under the proposal's lock,
/// with the acceptance. Each acceptance is appended to the team space's journal in the name of the rule before its item
/// changes, then the proposal is committed, also when the journal fails partway: the acceptances it kept are saved, and
/// the one it could not keep leaves its item, and the next ones, pending (PRD §11 Audit). Nothing is written to any repository.
/// </summary>
public sealed class AcceptAutomaticallyUseCase(
    IProposalRepository proposals,
    IUnitOfWork unitOfWork,
    IDecisionJournalGateway journal,
    IDecisionClock clock,
    IDeliverySources deliveries,
    ITeamAcceptanceRules rules)
{
    public void Handle(AcceptAutomaticallyCommand command)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        if (rules.Of(command.TeamSpaceId).Rule() is { } rule)
        {
            Accept(proposal, rule, command);
        }
    }

    private bool Checked(DomainProposal proposal, AcceptAutomaticallyCommand command)
    {
        return DeliveryGate.Check(proposal, deliveries.Filter, deliveries.Writer(command.TeamSpaceId), deliveries.Checks).Results().All(result => result.Outcome() == CheckOutcome.Passed);
    }

    private void Accept(DomainProposal proposal, AcceptanceRule rule, AcceptAutomaticallyCommand command)
    {
        try
        {
            proposal.AcceptAutomatically(rule, clock.Now(), new AcceptanceSafeguards(() => Checked(proposal, command),
                decided => journal.Record(command.TeamSpaceId, decided)));
        }
        finally
        {
            unitOfWork.Commit(proposal);
        }
    }
}
