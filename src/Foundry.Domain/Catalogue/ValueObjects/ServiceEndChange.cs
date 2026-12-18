namespace Foundry.Domain.Catalogue;

/// <summary>
/// A date until which a version stays served, fixed or moved (FR-305, Q4): the new date and the one it replaces, none when
/// it is the first one fixed for that version.
/// </summary>
public sealed record ServiceEndChange(ServiceEnd End, DateOnly? Previous);
