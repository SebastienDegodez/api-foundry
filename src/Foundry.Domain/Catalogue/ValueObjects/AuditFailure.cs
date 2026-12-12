namespace Foundry.Domain.Catalogue;

/// <summary>The last failed audit of the contract of an API (FR-102, NFR-03): when the pass of the catalogue could not audit it.</summary>
public sealed record AuditFailure(DateTimeOffset At);
