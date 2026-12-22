using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListPartnerCompaniesQuery"/> (FR-603, Q1, Q4): for an administrator of the instance alone, every partner
/// company, seeded or declared, by name, with its issuer, its administrator and the trace of its declaration.
/// </summary>
public sealed class ListPartnerCompaniesUseCase(IUserAuthorization authorization, IPartnerCompaniesGateway companies)
{
    public async Task<PartnerCompaniesViewModel> HandleAsync(ListPartnerCompaniesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        return new([.. (await companies.ReadAsync(cancellationToken)).Select(Shown)]);
    }

    private static PartnerCompanyViewModel Shown(PartnerDeclaration declaration)
    {
        var (company, federation) = declaration.Declared;
        return new(company.Id.Value, company.Name, federation.Issuer.Value, federation.Administrator?.Email, declaration.Trace?.By.Name, declaration.Trace?.At);
    }
}
