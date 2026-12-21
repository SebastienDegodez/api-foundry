using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerCatalogueQuery"/> (FR-601, FR-603, NFR-07): for a person of a partner company alone, else
/// <see cref="NotAPartnerException"/>, the view of their company the last pass wrote (<see cref="IKeptPartnerCataloguesGateway"/>),
/// never the internal view; empty before the first pass. The company is the one their identity names.
/// </summary>
public sealed class ReadPartnerCatalogueUseCase(IKeptPartnerCataloguesGateway catalogues, IPartnerCompanySettings companies, IUserAuthorization authorization)
{
    public async Task<PartnerCatalogueViewModel> HandleAsync(ReadPartnerCatalogueQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var view = await catalogues.ReadAsync(company, cancellationToken);
        var name = companies.Companies().FirstOrDefault(declared => declared.Id == company)?.Name ?? company.Value;
        return new(company.Value, name, [.. (view?.Apis ?? []).Select(PartnerApiViewModel.Of)]);
    }
}
