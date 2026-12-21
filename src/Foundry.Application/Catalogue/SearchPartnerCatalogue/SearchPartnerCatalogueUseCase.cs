using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="SearchPartnerCatalogueQuery"/> (FR-106, NFR-07): for a person of a partner company alone, else
/// <see cref="NotAPartnerException"/>, the APIs of the view of their company whose name each word typed starts a word of;
/// it searches that view alone, so a term that names only an API not open to the company finds nothing, as one that names
/// no API at all.
/// </summary>
public sealed class SearchPartnerCatalogueUseCase(IKeptPartnerCataloguesGateway catalogues, IUserAuthorization authorization)
{
    public async Task<PartnerSearchViewModel> HandleAsync(SearchPartnerCatalogueQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        var view = await catalogues.ReadAsync(company, cancellationToken);
        return new([.. (view?.Catalogue.Found(SearchWords.Of(query.Text)) ?? []).Select(PartnerApiViewModel.Of)]);
    }
}
