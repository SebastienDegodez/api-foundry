using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ExportPartnerCompanyQuery"/> (FR-601, FR-603, NFR-A02): for an administrator of the instance alone
/// (<see cref="IUserAuthorization.RequireAdministrator"/>), the file of a company an administrator declared
/// (<see cref="PartnerCompanies.DeclaredHere"/>) and of the APIs open to it, those they do not see in the catalogue counted and never named. Refused
/// with <see cref="CatalogueNotReadYetException"/> before the first pass: the file would say that no API is open. Nothing is kept
/// nor traced: the file is theirs.
/// </summary>
public sealed class ExportPartnerCompanyUseCase(
    IUserAuthorization authorization, IPartnerCompaniesGateway companies, IKeptCatalogueGateway catalogue, IKeptPartnerDecisionsGateway openings, IPartnerCompanyFilesGateway files)
{
    public async Task<ExportedPartnerCompanyViewModel> HandleAsync(ExportPartnerCompanyQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var company = (await companies.ReadAsync(cancellationToken)).DeclaredHere(query.Company);
        var seen = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken) ?? throw new CatalogueNotReadYetException();
        var open = (await openings.ReadAsync(cancellationToken)).OpenTo(company.Id);
        return new(company.Id.Value, files.Write(new PartnerCompanyExport(company, ExportedOpenings.Of(open, seen.Entries))));
    }
}
