using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ReportValueNotesQuery"/>: the notes on the values of the proposal's items that would leave, in item
/// order; or <see cref="ProposalNotFoundException"/>. Nothing is stored, no event is raised.
/// </summary>
public sealed class ReportValueNotesUseCase(IProposalRepository proposals)
{
    public async ValueTask<ValueNotesReportViewModel> HandleAsync(ReportValueNotesQuery query, CancellationToken cancellationToken)
    {
        var notes = new NotesOfLeavingItems();
        (await proposals.FindAsync(query.ProposalId, query.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(query.ProposalId)).DescribeTo(notes);
        return new ValueNotesReportViewModel(notes.Lines.ToValueList());
    }

    private sealed class NotesOfLeavingItems : IProposalDescription
    {
        internal List<ValueNotesReportViewModel.Line> Lines { get; } = [];

        public void Item(ReviewItemKey key, Provenance provenance, Decision decision)
        {
            if (decision.Leaves())
            {
                Lines.AddRange(provenance.Notes().Select(note => new ValueNotesReportViewModel.Line(key, note.Path, note.Reason)));
            }
        }
    }
}
