using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <c>DeclarePartnerCompanyUseCase</c> (FR-603): keeps a declaration, appended, never rewritten. The store decides
/// again, under its lock or by its constraints, on what it holds when it records it (<see cref="PartnerCompanies.Admit"/>), so
/// that two administrators never both declare one company or one issuer; a declaration of an identifier already kept is never
/// kept twice.
/// </summary>
public interface IPartnerCompanyJournalGateway : IPartnerCompaniesGateway
{
    /// <summary>Keeps this declaration under its identifier.</summary>
    Task RecordAsync(PartnerDeclarationId id, PartnerDeclaration declaration, CancellationToken cancellationToken);
}
