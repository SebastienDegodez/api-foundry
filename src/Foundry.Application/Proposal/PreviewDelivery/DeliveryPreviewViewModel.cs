using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of the preview of a delivery (E1.10): the files with their added and removed lines and their diff, each
/// change with its reason and the versioned algorithm that produced it, and the checks.
/// </summary>
public sealed record DeliveryPreviewViewModel(
    ProposalId ProposalId,
    ProposalSubject Subject,
    ValueList<DeliveryPreviewViewModel.FilePreview> Files,
    ValueList<DeliveryPreviewViewModel.Change> Changes,
    DeliveryVerdict Checks,
    bool Approved)
{
    /// <summary>A file that would leave: its path, its line counts and its diff.</summary>
    public sealed record FilePreview(string Path, int AddedLines, int RemovedLines, ValueList<DiffLine> Diff);

    /// <summary>One line of a diff: added, removed or unchanged, and its text.</summary>
    public sealed record DiffLine(LineKind Kind, string Text);

    /// <summary>How a line of a diff changes.</summary>
    public enum LineKind
    {
        Added,
        Removed,
        Unchanged,
    }

    /// <summary>A change: its item, its reason (the technique), the versioned algorithm that produced it and its severity.</summary>
    public sealed record Change(ReviewItemKey Item, string Reason, AlgorithmReference? Algorithm, Severity Severity);
}
