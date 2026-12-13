using Foundry.Application.Catalogue;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ICatalogueAudits"/> (EP-001-S03, FR-102): asks Contract governance's published
/// <see cref="AuditImportedContractUseCase"/>. The composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ContractGovernanceAudits(AuditImportedContractUseCase audits) : ICatalogueAudits
{
    public ImportedContractAudit AuditOf(ApiIdentity api, ApiOwner owner, string? auditedPrint) =>
        audits.Handle(new AuditImportedContractQuery(api, owner, auditedPrint));
}
