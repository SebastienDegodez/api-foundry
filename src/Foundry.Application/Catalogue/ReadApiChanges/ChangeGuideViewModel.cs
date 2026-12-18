namespace Foundry.Application.Catalogue;

/// <summary>
/// The migration guide under one breaking change of the « Changements » page (FR-304, NFR-03): published, with the
/// explanation and the calls before and after in C# as the owner team accepted them, the team that reviewed it and the
/// day, « ancien » once that review is older than the staleness threshold of the instance; or not published (still in
/// review, or rejected): « guide de migration non publié », nothing else shown, never presented as verified.
/// </summary>
public sealed record ChangeGuideViewModel(bool Published, string? Explanation, MigrationCallsViewModel? Calls, string? ReviewedBy, DateTimeOffset? ReviewedAt, bool Stale);
