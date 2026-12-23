using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the search of the « Portail partenaires » (FR-106, FR-602): the names found in the view of the company, the
/// APIs, then the operations, then the fields, 50 at most, and how many it found; none for a term that names nothing the
/// company sees, whatever it names inside.
/// </summary>
public sealed record PartnerSearchViewModel(IReadOnlyList<PartnerSearchResultViewModel> Results, int Total);

/// <summary>
/// A name found: the API with its version and the date it was verified, and, for an operation or a field, the operation as its
/// page names it, for a field its name.
/// </summary>
public sealed record PartnerSearchResultViewModel(CatalogueSearchResultKind Kind, PartnerApiViewModel Api, string? Operation, string? Field)
{
    internal static PartnerSearchResultViewModel Of(SearchHit hit, PartnerCatalogue catalogue) =>
        new(hit.Spot.Kind(), PartnerApiViewModel.Of(catalogue.Find(hit.Api.Name)!), hit.Spot.Operation, hit.Spot.Field);
}
