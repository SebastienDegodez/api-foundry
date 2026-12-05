namespace Foundry.Domain.Proposal;

/// <summary>
/// The notices the producer of a proposal reports about single operations, in the order it reported them (E1.2).
/// </summary>
internal sealed class Notices
{
    private readonly IReadOnlyList<Notice> notices;

    internal Notices(IReadOnlyList<Notice> notices)
    {
        this.notices = [.. notices];
    }

    internal void DescribeTo(IProposalDescription description)
    {
        foreach (Notice notice in notices)
        {
            description.Notice(notice);
        }
    }

    internal void RecordTo(IProposalRecording recording)
    {
        recording.Notices(notices);
    }
}
