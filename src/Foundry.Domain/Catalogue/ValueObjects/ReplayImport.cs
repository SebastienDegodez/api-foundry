namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a replay writes and what became of it in Microcks (FR-302, AC-03): its examples, and since when every one of them is
/// available on the mock of the version replayed, as the pass that first saw them dates it; none while they are not,
/// whatever its pull request became.
/// </summary>
public sealed record ReplayImport(ReplaySelection Selection, DateTimeOffset? ImportedAt);
