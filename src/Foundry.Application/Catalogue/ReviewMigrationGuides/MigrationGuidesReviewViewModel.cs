namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the review of the migration guides of an API (FR-304): the owner team the caller reviews for, and each
/// guide proposed, accepted or rejected, the most recent comparison first, in the order of its changes; no team and no
/// guide when the caller belongs to no team that owns the API.
/// </summary>
public sealed record MigrationGuidesReviewViewModel(string? Team, IReadOnlyList<MigrationGuideViewModel> Guides);
