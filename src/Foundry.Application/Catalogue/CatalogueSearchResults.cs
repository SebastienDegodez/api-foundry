using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>What the search of a view of the catalogue reads and answers, the internal view as the view of a partner company (FR-106).</summary>
internal static class CatalogueSearchResults
{
    /// <summary>An operation as a search finds it: its name, its group, the names of the fields of its request.</summary>
    internal static SearchableOperation Searchable(this CatalogueOperation operation) =>
        new(new OperationLabel(operation.Name, operation.Group), [.. operation.Fields.Select(field => field.Name)]);

    /// <summary>
    /// The operations of an Events API as a search finds them: also by the name and the title of each of their messages, and by the fields of their
    /// content and headers and the parameters of their address, named as their page names them; by their own name alone while their channel is not known.
    /// </summary>
    internal static IReadOnlyList<SearchableOperation> Searchable(this IReadOnlyList<CatalogueOperation> operations, CatalogueChannels? channels)
    {
        var byOperation = channels?.ByOperation();
        return [.. operations.Select(operation => operation.Searchable(byOperation?[operation.Name].FirstOrDefault()))];
    }

    /// <summary>
    /// The operations of a GraphQL API as a search finds them: also by the arguments they take and the fields they give, named as their page names them,
    /// by the names of their types and by what the schema says of them; by their own name alone while their schema is not known.
    /// </summary>
    internal static IReadOnlyList<SearchableOperation> SearchableBy(this IReadOnlyList<CatalogueOperation> operations, CatalogueGraphQl? kept)
    {
        var schema = (kept ?? CatalogueGraphQl.Unreadable).ToSchema();
        var described = schema.Operations().ToLookup(operation => operation.Key());
        var served = operations.Select(operation => described[operation.Key].FirstOrDefault()).OfType<GraphQlOperation>().DistinctBy(operation => operation.Key()).ToList();
        return operations.FoundBy(served.Select(operation => operation.Key()).Zip(new GraphQlSearch(schema.Types).NamesOf(served)));
    }

    /// <summary>
    /// The methods of a gRPC service as a search finds them: also by the fields and the names of the messages they lead to and by what the contract says of
    /// them; by their own name alone while its contract is not known.
    /// </summary>
    internal static IReadOnlyList<SearchableOperation> SearchableBy(this IReadOnlyList<CatalogueOperation> operations, GrpcServiceName service, CatalogueGrpc? kept)
    {
        var contract = kept ?? CatalogueGrpc.Unreadable;
        var described = contract.Methods.ToLookup(method => method.Name);
        var served = operations.Select(operation => described[operation.Key].FirstOrDefault()?.ToMethod()).OfType<GrpcMethod>().DistinctBy(method => method.Name()).ToList();
        return operations.FoundBy(served.Select(method => method.Name()).Zip(new GrpcSearch(service, contract.Types()).NamesOf(served)));
    }

    /// <summary>These operations with the names found for their key; by their own name alone when none were.</summary>
    private static IReadOnlyList<SearchableOperation> FoundBy(this IReadOnlyList<CatalogueOperation> operations, IEnumerable<(string Key, SearchedNames Names)> read)
    {
        var names = read.ToDictionary(found => found.Key, found => found.Names);
        return [.. operations.Select(operation => names.TryGetValue(operation.Key, out var found)
            ? new SearchableOperation(new OperationLabel(operation.Name, operation.Group), found)
            : operation.Searchable())];
    }

    private static SearchableOperation Searchable(this CatalogueOperation operation, CatalogueChannel? channel)
    {
        var messages = channel?.Messages ?? [];
        var fields = messages.SelectMany(message => message.OnItsPage().Payload.Fields.Concat(message.Headers?.Fields ?? []));
        return new(new OperationLabel(operation.Name, operation.Group), new SearchedNames(
            [.. (channel?.Parameters ?? []).Concat(fields).Select(field => field.Name).Distinct()],
            [.. messages.SelectMany(message => (string?[])[message.Name, message.Title]).OfType<string>()]));
    }

    /// <summary>What was found there: an API, an operation, a field or a skill of an agent.</summary>
    internal static CatalogueSearchResultKind Kind(this HitSpot spot) => spot switch
    {
        SkillHit => CatalogueSearchResultKind.Skill,
        FieldHit => CatalogueSearchResultKind.Field,
        OperationHit => CatalogueSearchResultKind.Operation,
        _ => CatalogueSearchResultKind.Api,
    };
}
