namespace Foundry.Domain.Proposal;

/// <summary>
/// What the producer of a proposal reports besides its items: its notes about the proposal as a whole (story #55)
/// and its notices about single operations (E1.2). Neither awaits a decision nor is delivered.
/// </summary>
internal sealed class ProducerReports
{
    private readonly ProposalNotes notes;
    private readonly Notices notices;

    internal ProducerReports(ProposalNotes notes, Notices notices)
    {
        this.notes = notes;
        this.notices = notices;
    }

    internal MergeStopCause? AutomaticMergeHold()
    {
        return notes.HoldsAny() ? MergeStopCause.ProducerReports : null;
    }

    internal void DescribeNotesTo(IProposalDescription description)
    {
        notes.DescribeTo(description);
    }

    internal void DescribeNoticesTo(IProposalDescription description)
    {
        notices.DescribeTo(description);
    }

    internal void RecordTo(IProposalRecording recording)
    {
        notes.RecordTo(recording);
        notices.RecordTo(recording);
    }
}
