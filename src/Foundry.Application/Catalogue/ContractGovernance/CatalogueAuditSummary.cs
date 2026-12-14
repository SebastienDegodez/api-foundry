namespace Foundry.Application.Catalogue;

/// <summary>
/// What the audit of the contract Microcks holds for an API answers the catalogue (EP-001-S03), raw: unchanged (nothing
/// audited), audited (the print of the contract, its errors and warnings) or failed (the code of the reason alone). No
/// finding, rule, location or ruleset name crosses it.
/// </summary>
public sealed record CatalogueAuditSummary(CatalogueAuditOutcome Outcome, string? Print, int Errors, int Warnings, string? FailureReason);

/// <summary>The three outcomes of the audit of a contract as the catalogue reads it (EP-001-S03).</summary>
public enum CatalogueAuditOutcome
{
    Unchanged,
    Audited,
    Failed,
}
