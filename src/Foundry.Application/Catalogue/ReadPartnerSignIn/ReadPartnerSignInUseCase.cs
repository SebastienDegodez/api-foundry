using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerSignInQuery"/> (FR-603, NFR-07), for anyone, signed out: the company whose portal is at this
/// address, so that its people choose « Se connecter avec Lumen Bank ». It never lists the companies: only the exact address
/// of a portal names its company; any other one answers <see cref="PartnerPageNotFoundException"/>.
/// </summary>
public sealed class ReadPartnerSignInUseCase(IRecentPartnerCompaniesGateway companies)
{
    public async Task<PartnerPortalViewModel> HandleAsync(ReadPartnerSignInQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return PartnerCompanyId.IsPartnerCompany(query.Company)
            && (await companies.ReadRecentAsync(cancellationToken)).Find(new PartnerCompanyId(query.Company)) is { Declared.Company: var company }
            ? new PartnerPortalViewModel(company.Id.Value, company.Name)
            : throw new PartnerPageNotFoundException();
    }
}
