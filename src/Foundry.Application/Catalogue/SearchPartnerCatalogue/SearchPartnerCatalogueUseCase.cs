using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="SearchPartnerCatalogueQuery"/> (FR-106, FR-602, NFR-07): for a person of a partner company alone, else
/// <see cref="NotAPartnerException"/>, the APIs, operations and fields of the view of their company of which each word typed
/// starts a word of the name. The inverted index (<see cref="CatalogueIndex"/>) is built from the document of the company
/// alone, at each search, so that it never holds what the document no longer does: a term that names only an API not open to
/// the company, or what is masked, finds nothing, as one that names nothing at all.
/// </summary>
public sealed class SearchPartnerCatalogueUseCase(IKeptPartnerCataloguesGateway catalogues, IUserAuthorization authorization)
{
    public async Task<PartnerSearchViewModel> HandleAsync(SearchPartnerCatalogueQuery query, CancellationToken cancellationToken)
    {
        var company = authorization.PartnerCompany() ?? throw new NotAPartnerException();
        if (await catalogues.ReadAsync(company, cancellationToken) is not { } view)
        {
            return new([], 0);
        }

        var found = CatalogueIndex.Of(view.Catalogue.Apis.Select(api => SearchableOf(api, view.Content(api.Name)))).Find(SearchWords.Of(query.Text));
        return new([.. found.Shown.Select(hit => PartnerSearchResultViewModel.Of(hit, view.Catalogue))], found.Total);
    }

    private static SearchableApi SearchableOf(PartnerApi api, PartnerApiContent? content) =>
        new(new ApiLabel(api.Api), [.. (content?.Contract.Operations ?? []).Select(CatalogueSearchResults.Searchable)]);
}
