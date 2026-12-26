namespace Foundry.Domain.Catalogue;

/// <summary>
/// When Microcks last imported an API (FR-102): the date its team and its version carry in the catalogue; unknown when
/// Microcks gives none. An unknown date is older than any known one.
/// </summary>
public sealed record ImportDate(DateTimeOffset? At);
