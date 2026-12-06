using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of the pull request a team folder change would open (E5.3): the file, its branch, its added and removed lines
/// and its diff, the title and body in the team space's language, and the flags of its no-secret check: a credential a team
/// dictionary holds, which does not stop the change (E1.10). The Java <c>TeamFolderChangePreview</c>.
/// </summary>
public sealed record TeamFolderChangePreviewViewModel(
    string Path,
    string Branch,
    int AddedLines,
    int RemovedLines,
    ValueList<DeliveryPreviewViewModel.DiffLine> Diff,
    string Title,
    string Body,
    ValueList<CheckIssue> Flags);
