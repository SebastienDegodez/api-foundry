namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// What the audit of an imported contract answers the catalogue (EP-001-S03), raw: unchanged (the print is the one it was
/// given, nothing audited), audited (the print of the contract, its errors and warnings) or failed (the code of the reason
/// alone). No finding, rule, location or ruleset name crosses it.
/// </summary>
public sealed record ImportedContractAudit(ImportedContractAuditOutcome Outcome, string? Print, int Errors, int Warnings, string? FailureReason);
