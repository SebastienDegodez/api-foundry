using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="SearchCatalogueQuery"/> (FR-106, NFR-02): the APIs, operations and fields of the catalogue the last
/// pass of the projection kept (<see cref="ICatalogueStoreGateway"/>, <see cref="IApiOperationsStoreGateway"/>), never
/// Microcks nor a team space, found in the inverted index of the internal view (<see cref="CatalogueIndex"/>). The index is
/// kept in memory with the pass it was built from, and built again, without a restart, at the first search after a new
/// pass of the projector, which reads every import into Microcks (Q3); or once an API whose operations the pass had not
/// described yet when the index was built has them (a search between the write of the catalogue and that of its
/// operations). An API without contract is found by its name alone: no operation is described for it. Two searches at the
/// very moment a pass changes may both build the index of that pass: they build the same, and the last one is kept.
/// </summary>
public sealed class SearchCatalogueUseCase(ICatalogueStoreGateway catalogue, IApiOperationsStoreGateway operations)
{
    private KeptIndex? kept;

    public CatalogueSearchViewModel Handle(SearchCatalogueQuery query)
    {
        var typed = SearchWords.Of(query.Text);
        var last = catalogue.Read();
        if (typed.IsBlank() || last is null)
        {
            return CatalogueSearchViewModel.None;
        }

        var found = IndexOf(last).Find(typed);
        return new([.. found.Shown.Select(ResultOf)], found.Total);
    }

    /// <summary>The index kept, while it is that of this pass and still complete; built again otherwise.</summary>
    private CatalogueIndex IndexOf(InternalCatalogue last)
    {
        var known = Volatile.Read(ref kept);
        if (known is not null && known.Pass == last.ProjectedAt && !known.Undescribed.Any(IsDescribed))
        {
            return known.Index;
        }

        var built = Built(last);
        Volatile.Write(ref kept, built);
        return built.Index;
    }

    private KeptIndex Built(InternalCatalogue last)
    {
        var apis = last.Entries.Select(entry => (Entry: entry, Described: entry.Proposal is null ? operations.Read(entry.Api.Identity) : null)).ToList();
        return new KeptIndex(
            last.ProjectedAt,
            CatalogueIndex.Of(apis.Select(api => new SearchableApi(api.Entry, [.. (api.Described?.Operations ?? []).Select(SearchableOf)]))),
            [.. apis.Where(api => api.Entry.Proposal is null && api.Described is null).Select(api => api.Entry.Api.Identity)]);
    }

    private bool IsDescribed(ApiIdentity api) => operations.Read(api) is not null;

    private static SearchableOperation SearchableOf(DescribedOperation operation) =>
        new(operation.Name, [.. operation.Fields.Select(field => field.Name)]);

    private static CatalogueSearchResultViewModel ResultOf(SearchHit hit) =>
        new(KindOf(hit.Spot), hit.Api.Api.Identity, hit.Api.Import.Owner, hit.Spot.Operation, hit.Spot.Field);

    private static CatalogueSearchResultKind KindOf(HitSpot spot) =>
        spot.Field is not null ? CatalogueSearchResultKind.Field
        : spot.Operation is not null ? CatalogueSearchResultKind.Operation
        : CatalogueSearchResultKind.Api;

    /// <summary>The index of a pass, and the APIs with a contract whose operations it did not find described.</summary>
    private sealed record KeptIndex(DateTimeOffset Pass, CatalogueIndex Index, IReadOnlyList<ApiIdentity> Undescribed);
}
