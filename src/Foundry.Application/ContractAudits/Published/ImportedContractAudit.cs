namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// What the audit of an imported contract answers the catalogue (EP-001-S03), raw: unchanged (nothing audited), audited
/// (the print of the contract, its errors and warnings) or failed (the code of the reason alone). No finding, rule,
/// location or ruleset name crosses it.
/// </summary>
public sealed record ImportedContractAudit(ImportedContractAuditOutcome Outcome, string? Print, int Errors, int Warnings, string? FailureReason)
{
    /// <summary>Nothing audited: what the catalogue keeps stays as it is.</summary>
    public static ImportedContractAudit Unchanged { get; } = new(ImportedContractAuditOutcome.Unchanged, null, 0, 0, null);

    /// <summary>The contract of this print, audited: its errors and its warnings.</summary>
    public static ImportedContractAudit Audited(string print, int errors, int warnings) =>
        new(ImportedContractAuditOutcome.Audited, print, errors, warnings, null);

    /// <summary>The contract could not be audited, for this reason.</summary>
    public static ImportedContractAudit Failed(string reason) => new(ImportedContractAuditOutcome.Failed, null, 0, 0, reason);
}
