namespace Foundry.Application.Catalogue;

/// <summary>
/// The audit of an API of the catalogue, as any internal team reads it (EP-001-S03, FR-102, NFR-03): the errors and the
/// warnings of its last successful audit and its date, and the date of its last failed audit; all none while it was never
/// audited. Never its detail.
/// </summary>
public sealed record CatalogueAuditViewModel(int? Errors, int? Warnings, DateTimeOffset? AuditedAt, DateTimeOffset? FailedAt);
