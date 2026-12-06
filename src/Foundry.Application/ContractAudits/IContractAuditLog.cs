namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port: where the audit says which contract it left out and why. It names the contract's key and a reason code, never
/// what the parser quoted of the content; the key arrives with its control characters escaped.
/// </summary>
public interface IContractAuditLog
{
    void LeftOut(string key, string reason);
}
