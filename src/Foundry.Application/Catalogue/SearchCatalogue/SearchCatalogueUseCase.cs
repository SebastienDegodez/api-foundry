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

    public async Task<CatalogueSearchViewModel> HandleAsync(SearchCatalogueQuery query, CancellationToken cancellationToken)
    {
        var typed = SearchWords.Of(query.Text);
        var last = await catalogue.ReadAsync(cancellationToken);
        if (typed.IsBlank() || last is null)
        {
            return CatalogueSearchViewModel.None;
        }

        var found = (await IndexOfAsync(last, cancellationToken)).Find(typed);
        return new([.. found.Shown.Select(ResultOf)], found.Total);
    }

    /// <summary>The index kept, while it is that of this pass and still complete; built again otherwise.</summary>
    private async Task<CatalogueIndex> IndexOfAsync(InternalCatalogue last, CancellationToken cancellationToken)
    {
        var known = Volatile.Read(ref kept);
        if (known is not null && known.Pass == last.ProjectedAt && !await AnyDescribedAsync(known.Undescribed, cancellationToken))
        {
            return known.Index;
        }

        var built = await BuiltAsync(last, cancellationToken);
        Volatile.Write(ref kept, built);
        return built.Index;
    }

    private async Task<KeptIndex> BuiltAsync(InternalCatalogue last, CancellationToken cancellationToken)
    {
        var apis = new List<(CatalogueEntry Entry, CatalogueOperationDescription? Described)>();
        foreach (var entry in last.Entries)
        {
            apis.Add((entry, entry.Proposal is null ? await operations.ReadAsync(entry.Api.Identity, cancellationToken) : null));
        }

        return new KeptIndex(
            last.ProjectedAt,
            CatalogueIndex.Of(apis.Select(api => new SearchableApi(api.Entry, [.. (api.Described?.Operations ?? []).Select(SearchableOf)]))),
            [.. apis.Where(api => api.Entry.Proposal is null && api.Described is null).Select(api => api.Entry.Api.Identity)]);
    }

    /// <summary>Whether one of these APIs has its operations described by now, that is, a pass described them after the index was built.</summary>
    private async Task<bool> AnyDescribedAsync(IReadOnlyList<ApiIdentity> undescribed, CancellationToken cancellationToken)
    {
        foreach (var api in undescribed)
        {
            if (await operations.ReadAsync(api, cancellationToken) is not null)
            {
                return true;
            }
        }

        return false;
    }

    private static SearchableOperation SearchableOf(CatalogueOperation operation) =>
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
