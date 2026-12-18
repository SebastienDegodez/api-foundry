namespace Foundry.Domain.Catalogue;

/// <summary>Where a replay stands (FR-302): its pull request, opened, and its examples, imported or not.</summary>
public sealed record ReplayProgress(ReplayOpening Opening, ReplayImport Import);
