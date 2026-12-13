using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="CorrectItemCommand"/>: the proposal holds the value against the contract and corrects it in the item
/// and in its example, through the <see cref="ExampleEditing"/> (E5.5), and is committed; the correction is journaled with
/// its reviewer, the value it replaced and its time (E1.13, E5.1); then the team memory learns the value written (E4.2,
/// Team context's <see cref="RememberCorrectionCommand"/>).
/// </summary>
public sealed class CorrectItemUseCase
{
    private readonly IProposalRepository proposals;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDecisionJournalGateway journal;
    private readonly IDecisionClock clock;
    private readonly ExampleEditing editing;
    private readonly RememberCorrectionUseCase memory;
    private readonly ICorrectionLog log;

    public CorrectItemUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal,
        IDecisionClock clock, ExampleEditing editing)
        : this(proposals, unitOfWork, journal, clock, editing, new RememberCorrectionUseCase(IMemoryJournalGateway.None()), new NoCorrectionLog())
    {
    }

    /// <summary>The same correction, which then teaches the team memory of Team context (E4.2).</summary>
    public CorrectItemUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal,
        IDecisionClock clock, ExampleEditing editing, RememberCorrectionUseCase memory, ICorrectionLog log)
    {
        this.proposals = proposals;
        this.unitOfWork = unitOfWork;
        this.journal = journal;
        this.clock = clock;
        this.editing = editing;
        this.memory = memory;
        this.log = log;
    }

    public void Handle(CorrectItemCommand command)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId) ?? throw new ProposalNotFoundException(command.ProposalId);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        ProposalItemDecided decided = proposal.Correct(command.Key, command.Correction, stamp, editing);
        journal.Record(command.TeamSpaceId, decided);
        unitOfWork.Commit(proposal);
        Remember(new RememberCorrectionCommand(command.TeamSpaceId, command.ProposalId.Value, command.Correction.Path.Text,
            command.Correction.Value.Text, command.Reviewer.Name));
    }

    /// <summary>The correction is committed and journaled already: a memory that cannot learn it is logged, never a refusal of the correction.</summary>
    private void Remember(RememberCorrectionCommand correction)
    {
        try
        {
            memory.Remember(correction);
        }
        catch (Exception unlearned) when (unlearned is not OutOfMemoryException)
        {
            log.MemoryNotLearned(correction.TeamSpaceId, unlearned.GetType().Name);
        }
    }
}
