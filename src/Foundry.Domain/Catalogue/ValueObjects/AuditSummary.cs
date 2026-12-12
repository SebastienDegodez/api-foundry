namespace Foundry.Domain.Catalogue;

/// <summary>
/// The summary of a successful audit of the contract of an API, as any internal team reads it (FR-102, NFR-03): its
/// errors and warnings, and when the pass of the catalogue audited it. Never its detail, which stays with the owner team.
/// </summary>
public sealed record AuditSummary(FindingCounts Counts, DateTimeOffset AuditedAt);
