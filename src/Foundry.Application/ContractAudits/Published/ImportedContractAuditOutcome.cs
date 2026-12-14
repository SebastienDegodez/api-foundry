namespace Foundry.Application.ContractAudits.Published;

/// <summary>The three outcomes of the audit of an imported contract (EP-001-S03).</summary>
public enum ImportedContractAuditOutcome
{
    Unchanged,
    Audited,
    Failed,
}
