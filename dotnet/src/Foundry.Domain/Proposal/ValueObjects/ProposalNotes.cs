namespace Foundry.Domain.Proposal;

/// <summary>
/// The notes the producer of a proposal reports about it as a whole, in the order it reported them (story #55).
/// </summary>
internal sealed class ProposalNotes
{
    private readonly IReadOnlyList<ProposalNote> notes;

    internal ProposalNotes(IReadOnlyList<ProposalNote> notes)
    {
        this.notes = [.. notes];
    }

    internal bool HoldsAny()
    {
        return notes.Count > 0;
    }

    internal void DescribeTo(IProposalDescription description)
    {
        description.Notes(notes);
    }

    internal void RecordTo(IProposalRecording recording)
    {
        recording.Notes(notes);
    }
}
