using Foundry.Application.ContractAudits;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="SearchCatalogueQuery"/> (FR-106, NFR-02), for the top bar of the portal and for the tool search_apis
/// of API Foundry MCP, which calls it on behalf of the person who connected the agent (FR-203, EP-002-S03): the APIs,
/// operations and fields of the catalogue the last pass of the projection kept (<see cref="IKeptCatalogueGateway"/>,
/// <see cref="IKeptApiOperationsGateway"/>), never Microcks nor a team space, found in the inverted index of the internal
/// view (<see cref="CatalogueIndex"/>), each with the contract / traffic divergences of its API as the pass dated them. The index is
/// kept in memory with the pass it was built from, and built again, without a restart, at the first search after a new
/// pass of the projector, which reads every import into Microcks (Q3); or once an API whose operations the pass had not
/// described yet when the index was built has them (a search between the write of the catalogue and that of its
/// operations). An API without contract is found by its name alone: no operation is described for it. Two searches at the
/// very moment a pass changes may both build the index of that pass: they build the same, and the last one is kept. The
/// internal catalogue is searched by an internal person alone: an identity of a partner company is refused
/// (<see cref="IUserAuthorization.RequireInternalUser"/>, FR-603, NFR-07); it searches the view of its company instead.
/// </summary>
public sealed class SearchCatalogueUseCase(IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IUserAuthorization authorization)
{
    private KeptIndex? kept;

    public async Task<CatalogueSearchViewModel> HandleAsync(SearchCatalogueQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var typed = SearchWords.Of(query.Text);
        var last = await catalogue.ReadAsync(cancellationToken);
        if (typed.IsBlank() || last is null)
        {
            return CatalogueSearchViewModel.None;
        }

        var seen = last.SeenBy(authorization.TeamSpaces(), await catalogue.PrivateApisAsync(cancellationToken));
        var found = (await IndexOfAsync(last, cancellationToken)).Find(typed, seen.Entries);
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
        return await undescribed.ToAsyncEnumerable().AnyAsync(
            async (api, token) => await operations.ReadAsync(api, token) is not null, cancellationToken);
    }

    private static SearchableOperation SearchableOf(CatalogueOperation operation) =>
        new(new OperationLabel(operation.Name, operation.Group), [.. operation.Fields.Select(field => field.Name)]);

    private static CatalogueSearchResultViewModel ResultOf(SearchHit hit) =>
        new(KindOf(hit.Spot), hit.Api.Api.Identity, hit.Api.Import.Owner, hit.Spot.Operation, hit.Spot.Field)
        {
            Divergences = hit.Api.Divergences.Check is { } check
                ? new CatalogueSearchDivergencesViewModel(check.Counts.Breaking, check.Counts.NonBreaking, check.Counts.Accepted, check.CheckedAt)
                : null,
        };

    private static CatalogueSearchResultKind KindOf(HitSpot spot) =>
        spot.Field is not null ? CatalogueSearchResultKind.Field
        : spot.Operation is not null ? CatalogueSearchResultKind.Operation
        : CatalogueSearchResultKind.Api;

    /// <summary>The index of a pass, and the APIs with a contract whose operations it did not find described.</summary>
    private sealed record KeptIndex(DateTimeOffset Pass, CatalogueIndex Index, IReadOnlyList<ApiIdentity> Undescribed);
}
