using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="ProjectCatalogueUseCase"/> (EP-001-S03, FR-102): the audit of the contract Microcks holds for an
/// API of the catalogue, as Contract governance publishes it. Owned by the catalogue, so that no use case of the catalogue
/// calls the use case of Contract governance: the adapter does. « Unchanged » when the print of the contract is
/// <paramref name="auditedPrint"/> or its owner is unknown; « failed » with its reason when it cannot be audited, never thrown.
/// </summary>
public interface ICatalogueAudits
{
    CatalogueAuditSummary AuditOf(ApiIdentity api, ApiOwner owner, string? auditedPrint);

    /// <summary>The async twin of <see cref="AuditOf"/>.</summary>
    ValueTask<CatalogueAuditSummary> AuditOfAsync(ApiIdentity api, ApiOwner owner, string? auditedPrint, CancellationToken cancellationToken);
}
