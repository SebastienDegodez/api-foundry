namespace Foundry.Domain.Catalogue;

/// <summary>
/// The identifier of the migration guide of one breaking change of a version proposed (FR-304): the first sixteen
/// hexadecimal digits of the SHA-256 of the API, the pull request, the print of the shape proposed, the operation and the
/// change. A new head that changes the shape proposed gives new guides, to review again.
/// </summary>
public sealed record MigrationGuideId(string Text);
