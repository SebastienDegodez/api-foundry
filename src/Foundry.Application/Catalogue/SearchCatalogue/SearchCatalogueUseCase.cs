using Foundry.Application.ContractAudits;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="SearchCatalogueQuery"/> (FR-106, NFR-02), for the top bar of the portal and for the tool search_apis
/// of API Foundry MCP, which calls it on behalf of the person who connected the agent (FR-203, EP-002-S03): the APIs,
/// operations and fields of the catalogue the last pass of the projection kept (<see cref="IKeptCatalogueGateway"/>,
/// <see cref="ISearchedApisSources"/>), never Microcks nor a team space, found in the inverted index of the internal
/// view (<see cref="CatalogueIndex"/>), each with the contract / traffic divergences of its API as the pass dated them. The index is
/// kept in memory with the pass it was built from, and built again, without a restart, at the first search after one of
/// these: a new pass of the projector, which reads every import into Microcks (Q3); the restoration of an API that was
/// deleted when the index was built (A2.9); a card of an agent published, changed or withdrawn, whose skills are found by their name, what they
/// do and their keywords (<see cref="IKeptAgentCardsGateway"/>); the description of the operations of an API that had none then (a search
/// between the write of the catalogue and that of its operations). A channel of an Events API is found by its messages, their title included, and by the fields of their content, of their
/// headers and of its address; an operation of a GraphQL API by its arguments, the fields and the types it gives, and what its schema says of it; a method of a gRPC service by the fields and the names of its messages and what its contract says of it, and the service by what this contract says of it. An API without contract is found by its name alone: no operation is described for it; so is one no team owns, whose
/// operations and fields nobody reads (A4.2). Two searches at the
/// very moment a pass changes may both build the index of that pass: they build the same, and the last one is kept. The
/// internal catalogue is searched by an internal person alone: an identity of a partner company is refused
/// (<see cref="IUserAuthorization.RequireInternalUser"/>, FR-603, NFR-07); it searches the view of its company instead.
/// </summary>
public sealed class SearchCatalogueUseCase(IKeptCatalogueGateway catalogue, ISearchedApisSources sources, IKeptAgentCardsGateway cards, IAgentCardReaderGateway reader, IUserAuthorization authorization)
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

        var seen = await SeenCatalogue.SeenAsync(last, catalogue, authorization.TeamSpaces(), cancellationToken);
        var found = (await IndexOfAsync(last, cancellationToken)).Find(typed, seen.Entries);
        return new([.. found.Shown.Select(hit => ResultOf(hit, seen.Entries.Named(hit.Api.Name)!))], found.Total);
    }

    /// <summary>The index kept, while it is that of this pass and still complete; built again otherwise.</summary>
    private async Task<CatalogueIndex> IndexOfAsync(InternalCatalogue last, CancellationToken cancellationToken)
    {
        var known = Volatile.Read(ref kept);
        var published = await cards.PublishedAmongAsync([.. last.Entries.Where(entry => entry.Proposal is null).Select(entry => entry.Api.Identity.Name)], cancellationToken);
        if (known is not null && known.Pass == last.ProjectedAt && known.Holds(last) && known.Cards.SetEquals(published) && !await AnyDescribedAsync(known.Undescribed, cancellationToken))
        {
            return known.Index;
        }

        var built = await BuiltAsync(last, published, cancellationToken);
        Volatile.Write(ref kept, built);
        return built.Index;
    }

    private async Task<KeptIndex> BuiltAsync(InternalCatalogue last, IReadOnlyDictionary<ApiName, PublishedAgentCard> published, CancellationToken cancellationToken)
    {
        var apis = new List<(CatalogueEntry Entry, DescribedForSearch Described)>();
        foreach (var entry in last.Entries)
        {
            apis.Add((entry, entry.Proposal is null ? await DescribedAsync(entry.Api, cancellationToken) : new([], true)));
        }

        return new KeptIndex(
            last.ProjectedAt,
            CatalogueIndex.Of(apis.Select(api => new SearchableApi(api.Entry, new SearchableContents(
                api.Described.Operations,
                api.Entry.Proposal is null && published.TryGetValue(api.Entry.Api.Identity.Name, out var card) ? [.. reader.Read(card.Text.Written).Skills] : []), api.Described.Said))),
            [.. apis.Where(api => !api.Described.Whole).Select(api => api.Entry.Api)],
            [.. apis.Select(api => api.Entry.Api.Identity.Name)],
            [.. published]);
    }

    /// <summary>What a pass described of an API with a contract: its operations, those of an Events API with the messages and the fields of their channels, those of a GraphQL API with their arguments, their fields and their types, those of a gRPC service with their messages.</summary>
    private async Task<DescribedForSearch> DescribedAsync(ServedApi api, CancellationToken cancellationToken)
    {
        if ((await sources.OperationsOfAsync(api.Identity, cancellationToken))?.Operations is not { } operations)
        {
            return new([], false);
        }

        if (api.ServesEvents())
        {
            var channels = await sources.ChannelsOfAsync(api.Identity, cancellationToken);
            return new([.. operations.Searchable(channels)], channels is not null);
        }

        if (api.ServesGraphQl())
        {
            var schema = await sources.GraphQlOfAsync(api.Identity, cancellationToken);
            return new([.. operations.SearchableBy(schema)], schema is not null);
        }

        if (api.ServesGrpc())
        {
            var contract = await sources.GrpcOfAsync(api.Identity, cancellationToken);
            return new([.. operations.SearchableBy(new GrpcServiceName(api.Identity.Name.Value), contract)], contract is not null) { Said = contract?.Description is { } said ? [said] : [] };
        }

        return new([.. operations.Select(CatalogueSearchResults.Searchable)], true);
    }

    /// <summary>Whether one of these APIs is described by now, that is, a pass described it after the index was built.</summary>
    private async Task<bool> AnyDescribedAsync(IReadOnlyList<ServedApi> undescribed, CancellationToken cancellationToken)
    {
        return await undescribed.ToAsyncEnumerable().AnyAsync(
            async (api, token) => (await DescribedAsync(api, token)).Whole, cancellationToken);
    }

    private static CatalogueSearchResultViewModel ResultOf(SearchHit hit, CatalogueEntry api) =>
        new(hit.Spot.Kind(), hit.Api, api.Import.Owner, hit.Spot.Operation, hit.Spot.Field)
        {
            Skill = hit.Spot.Skill,
            Protocol = api.Api.Protocol.Name,
            ImportedAt = api.Import.Date.At,
            Divergences = api.Divergences.Check is { } check
                ? new CatalogueSearchDivergencesViewModel(check.Counts.Breaking, check.Counts.NonBreaking, check.Counts.Accepted, check.CheckedAt)
                : null,
        };

    /// <summary>The operations of an API as a search finds them, and whether the pass described all it describes: not before it kept its operations, nor the channels of an Events API, the schema of a GraphQL one or the contract of a gRPC one.</summary>
    private sealed record DescribedForSearch(ValueList<SearchableOperation> Operations, bool Whole)
    {
        /// <summary>What the contract says of the whole API; none for a protocol whose contract Foundry does not search so.</summary>
        public ValueList<string> Said { get; init; } = [];
    }

    /// <summary>The index of a pass, the APIs with a contract it did not find wholly described, the names of all it holds, and the cards it was built from.</summary>
    private sealed record KeptIndex(DateTimeOffset Pass, CatalogueIndex Index, IReadOnlyList<ServedApi> Undescribed, HashSet<ApiName> Names, HashSet<KeyValuePair<ApiName, PublishedAgentCard>> Cards)
    {
        /// <summary>Whether it holds every API of this catalogue: one restored since comes back without waiting for a pass (A2.9), one deleted is left out of what is found.</summary>
        public bool Holds(InternalCatalogue catalogue) => catalogue.Entries.All(entry => Names.Contains(entry.Api.Identity.Name));
    }
}
