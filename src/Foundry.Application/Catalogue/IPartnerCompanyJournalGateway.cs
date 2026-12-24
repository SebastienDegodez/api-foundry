using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the decisions about the partner companies (FR-603): keeps a declaration, a change or a withdrawal, appended, never
/// rewritten. The store decides again, under its lock, on what it holds when it records it
/// (<see cref="PartnerCompanies.Admit"/>), so that two administrators never both declare one company or one issuer, nor one
/// overwrite what the other just decided; a decision of an identifier already kept is never kept twice.
/// </summary>
public interface IPartnerCompanyJournalGateway : IPartnerCompaniesGateway
{
    /// <summary>Keeps this decision under its identifier.</summary>
    Task RecordAsync(PartnerCompanyDecision decision, CancellationToken cancellationToken);
}
