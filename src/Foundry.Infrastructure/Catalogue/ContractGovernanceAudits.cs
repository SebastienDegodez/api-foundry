using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="ICatalogueAudits"/> (EP-001-S03, FR-102): asks Contract governance's published
/// <see cref="IImportedContractAudits"/> and translates the answer into the catalogue's own record, field by field. The
/// composition of the two contexts lives here, never in a use case.
/// </summary>
public sealed class ContractGovernanceAudits(IImportedContractAudits audits) : ICatalogueAudits
{
    public CatalogueAuditSummary AuditOf(ApiIdentity api, ApiOwner owner, string? auditedPrint) =>
        Answered(audits.Audit(new AuditImportedContractQuery(api, owner, auditedPrint)));

    /// <summary>Pure translation of the published query, which answers in the thread of the caller: nothing is awaited here.</summary>
    public ValueTask<CatalogueAuditSummary> AuditOfAsync(ApiIdentity api, ApiOwner owner, string? auditedPrint, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AuditOf(api, owner, auditedPrint));

    private static CatalogueAuditSummary Answered(ImportedContractAudit answer) =>
        new(Outcome(answer.Outcome), answer.Print, answer.Errors, answer.Warnings, answer.FailureReason);

    private static CatalogueAuditOutcome Outcome(ImportedContractAuditOutcome outcome) => outcome switch
    {
        ImportedContractAuditOutcome.Audited => CatalogueAuditOutcome.Audited,
        ImportedContractAuditOutcome.Failed => CatalogueAuditOutcome.Failed,
        _ => CatalogueAuditOutcome.Unchanged,
    };
}
