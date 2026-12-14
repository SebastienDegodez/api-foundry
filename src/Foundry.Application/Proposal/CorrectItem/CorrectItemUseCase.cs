using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="CorrectItemCommand"/>: the proposal holds the value against the contract and corrects it in the item
/// and in its example, through the <see cref="ExampleEditing"/> (E5.5), and is committed; the correction is journaled with
/// its reviewer, the value it replaced and its time (E1.13, E5.1). Once committed, the correction is published
/// (<see cref="ProposalItemCorrected"/>, E4.2): the team memory of Team context learns the value written. A failing handler
/// is logged by the publisher; it never refuses the correction.
/// </summary>
public sealed class CorrectItemUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal,
    ICorrectionSources sources, IDomainEventPublisher publisher)
{
    public async Task HandleAsync(CorrectItemCommand command, CancellationToken cancellationToken)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId) ?? throw new ProposalNotFoundException(command.ProposalId);
        var stamp = new DecisionStamp(command.Reviewer, sources.Now());
        ItemCorrected corrected = proposal.Correct(command.Key, command.Correction, stamp, sources.Editing());
        journal.Record(command.TeamSpaceId, corrected.Decision);
        unitOfWork.Commit(proposal);
        await publisher.PublishAsync(new ProposalItemCorrected(command.TeamSpaceId, command.ProposalId.Value,
            command.Correction.Path.Text, command.Correction.Value.Text, command.Reviewer.Name), cancellationToken).ConfigureAwait(false);
    }
}
