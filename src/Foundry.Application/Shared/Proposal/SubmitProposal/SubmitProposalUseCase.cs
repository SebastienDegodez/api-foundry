using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Proposal;

/// <summary>
/// Handles <see cref="SubmitProposalCommand"/>: maps the published records to a new proposal whose items all await a
/// decision, with the coverage report of what the submission could not cover, and commits it; then, when it is given the
/// team's rule, lets that rule accept what it accepts (E4.3).
/// </summary>
public sealed class SubmitProposalUseCase
{
    private readonly IUnitOfWork unitOfWork;
    private readonly Action<AcceptAutomaticallyCommand> teamRule;
    private readonly Func<AcceptAutomaticallyCommand, CancellationToken, Task> asyncTeamRule;
    private readonly ISubmissionLog log;

    /// <summary>A submission no rule follows: every item awaits a person.</summary>
    public SubmitProposalUseCase(IUnitOfWork unitOfWork)
        : this(unitOfWork, _ => { }, (_, _) => Task.CompletedTask, ISubmissionLog.Silent)
    {
    }

    /// <summary>
    /// A submission followed by the team's explicit rule of automatic acceptance (E4.3), once the proposal is committed;
    /// a failure of the rule is told to <paramref name="log"/>. <see cref="Handle"/> follows it with
    /// <paramref name="teamRule"/>, <see cref="HandleAsync"/> with <paramref name="asyncTeamRule"/>.
    /// </summary>
    public SubmitProposalUseCase(IUnitOfWork unitOfWork, Action<AcceptAutomaticallyCommand> teamRule,
        Func<AcceptAutomaticallyCommand, CancellationToken, Task> asyncTeamRule, ISubmissionLog log)
    {
        this.unitOfWork = unitOfWork;
        this.teamRule = teamRule;
        this.asyncTeamRule = asyncTeamRule;
        this.log = log;
    }

    /// <summary>
    /// The synchronous entry behind the synchronous port IProposalSubmissions.Submit (it goes with YDe7): it saves with
    /// <see cref="IUnitOfWork.Commit"/> and follows with the synchronous rule. <see cref="HandleAsync"/> is the one of every caller.
    /// </summary>
    public void Handle(SubmitProposalCommand command)
    {
        unitOfWork.Commit(Submitted(command));
        AcceptAutomatically(new AcceptAutomaticallyCommand(new ProposalId(command.ProposalId), command.TeamSpaceId));
    }

    public async Task HandleAsync(SubmitProposalCommand command, CancellationToken cancellationToken)
    {
        await unitOfWork.CommitAsync(Submitted(command), cancellationToken);
        await AcceptAutomaticallyAsync(new AcceptAutomaticallyCommand(new ProposalId(command.ProposalId), command.TeamSpaceId), cancellationToken);
    }

    private static Foundry.Domain.Proposal.Proposal Submitted(SubmitProposalCommand command)
    {
        ProposedContent content = new(
            new ProposalSubject(ApiIdentity.Of(command.ApiName, command.ApiVersion), new FileStem(command.FileStem)),
            new ProposedFiles(command.Files.Select(file => new ProposedFile(file.Path, file.Content))),
            new CoverageReport(command.Uncovered.Select(Gap).ToValueList()));
        return Foundry.Domain.Proposal.Proposal.Submit(
            new ProposalId(command.ProposalId),
            command.TeamSpaceId,
            new ProposedDelivery(content, command.Contract is null ? null : new SourceContract(command.Contract.Path, command.Contract.Content)),
            [.. command.Items.Select(Pending)],
            [.. command.Notices.Select(notice => new Notice(notice.Operation, notice.Reason))],
            [.. command.Notes.Select(note => new ProposalNote(note.Reason, note.Parameters))]);
    }

    /// <summary>
    /// The team's rule never fails a committed submission: whatever it could not do leaves the items it did not accept
    /// pending, for a person (E4.3).
    /// </summary>
    private void AcceptAutomatically(AcceptAutomaticallyCommand command)
    {
        try
        {
            teamRule(command);
        }
#pragma warning disable CA1031 // The team's rule, whatever the reason it fails, never fails a committed submission.
        catch (Exception failure) when (failure is not OutOfMemoryException)
#pragma warning restore CA1031
        // Stryker disable once all : operator log text, not mutated (Sebastien, 2026-12-06)
        {
            log.RuleCouldNotAccept(command.ProposalId.Value, failure);
        }
    }

    /// <summary>The asynchronous form of the rule: it never fails a committed submission either, not even at the stop of the caller: the rule is then not taken, and logged.</summary>
    private async Task AcceptAutomaticallyAsync(AcceptAutomaticallyCommand command, CancellationToken cancellationToken)
    {
        try
        {
            await asyncTeamRule(command, cancellationToken);
        }
#pragma warning disable CA1031 // The team's rule, whatever the reason it fails, never fails a committed submission.
        catch (Exception failure) when (failure is not OutOfMemoryException)
#pragma warning restore CA1031
        // Stryker disable once all : operator log text, not mutated (Sebastien, 2026-12-06)
        {
            log.RuleCouldNotAccept(command.ProposalId.Value, failure);
        }
    }

    private static ReviewItem Pending(ReviewItemDraft draft)
    {
        return ReviewItem.Pending(
            new ReviewItemKey(draft.Operation, new ItemName(draft.ItemName)),
            new Provenance(
                draft.Technique,
                draft.Algorithm,
                new ItemValues(
                    draft.Values.Select(value => new ValueProvenance(value.Path, value.Value, value.Origin)).ToValueList(),
                    draft.Notes.Select(note => new ItemNote(note.Path, note.Reason)).ToValueList()),
                new TraceSource(
                    draft.Scenario is null ? null : new ScenarioProvenance(draft.Scenario.Reference, draft.Scenario.Link),
                    draft.ObservedCalls is null ? null : new RepresentedCalls(draft.ObservedCalls.Value))),
            draft.Severity is null ? Severity.Compatible : Severities.Named(draft.Severity));
    }

    private static CoverageGap Gap(CoverageGapDraft draft)
    {
        return new CoverageGap(draft.Operation, draft.Field, new Provenance(draft.Technique, draft.Algorithm), draft.Reason);
    }
}
