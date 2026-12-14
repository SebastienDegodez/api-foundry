using Foundry.Application.Shared;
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
    /// <summary>
    /// The synchronous entry of <see cref="Foundry.Application.Shared.Proposal.SubmitProposalUseCase.Handle"/>, which the
    /// pipeline generation still calls (YPg); <see cref="HandleAsync"/> is the one of every other caller.
    /// </summary>
    public void Handle(AcceptAutomaticallyCommand command)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        if (rules.Of(command.TeamSpaceId).Rule() is { } rule)
        {
            Accept(proposal, rule, command);
        }
    }

    /// <summary>The asynchronous form of <see cref="Handle"/>: every read, journal write and save is awaited.</summary>
    public async Task HandleAsync(AcceptAutomaticallyCommand command, CancellationToken cancellationToken)
    {
        var proposal = await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        if ((await rules.OfAsync(command.TeamSpaceId, cancellationToken)).Rule() is { } rule)
        {
            await AcceptAsync(proposal, rule, command, cancellationToken);
        }
    }

    private async Task AcceptAsync(DomainProposal proposal, AcceptanceRule rule, AcceptAutomaticallyCommand command, CancellationToken cancellationToken)
    {
        bool deliverable = proposal.AwaitsApproval() && await CheckedAsync(proposal, command, cancellationToken);
        IReadOnlyList<ProposalItemDecided> decisions = proposal.AutomaticAcceptances(rule, clock.Now(), deliverable);
        if (decisions.Count == 0)
        {
            return;
        }

        // Before the first journal entry the stop token cuts; from then on the entries and the commit finish together.
        using WriteBudget budget = WriteBudget.After(cancellationToken);
        int kept = 0;
        try
        {
            foreach (ProposalItemDecided decided in decisions)
            {
                await journal.RecordAsync(command.TeamSpaceId, decided, budget.Token);
                proposal.KeepAutomaticAcceptance(decided);
                kept++;
            }
        }
        finally
        {
            if (kept > 0)
            {
                await unitOfWork.CommitAsync(proposal, budget.Token);
            }
        }
    }

    private async Task<bool> CheckedAsync(DomainProposal proposal, AcceptAutomaticallyCommand command, CancellationToken cancellationToken)
    {
        IPullRequestWriter writer = await deliveries.WriterAsync(command.TeamSpaceId, cancellationToken);
        CheckReport report = await deliveries.CheckAsync(DeliveryGate.Candidate(proposal, deliveries.Filter, writer), cancellationToken);
        return report.Results().All(result => result.Outcome() == CheckOutcome.Passed);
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
