namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (EP-001-S03, FR-102): the audit of the contract Microcks holds for an
/// imported API, as a plain record. Implemented by
/// ImportedContractAudits.
/// </summary>
public interface IImportedContractAudits
{
    /// <summary>Never thrown: an audit that cannot be made answers « failed » with its reason.</summary>
    ValueTask<ImportedContractAudit> AuditAsync(AuditImportedContractQuery query, CancellationToken cancellationToken);
}
