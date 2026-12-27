using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// How the operations of an OpenAPI contract are called and what they answer, a shared parameter, body or response read as if
/// it were written in the operation. The errors each one is expected to declare are given, by operation.
/// </summary>
internal static class DeclaredCalls
{
    internal static ContractCalls Of(OpenApiDocument api, IReadOnlyDictionary<string, IReadOnlyList<string>> expectedErrors) =>
        new(new ContractEntry(new ServerAddresses(Addresses(api)), DeclaredAccess.SchemesOf(api)), new CallableOperations([.. OperationsOf(api).Select(found => Operation(found, DeclaredAccess.Of(found.Operation, api), expectedErrors))]));

    /// <summary>The operations of a contract, each with its path.</summary>
    internal static IEnumerable<PathOperation> OperationsOf(OpenApiDocument api) =>
        from path in api.Paths
        where path.Value is not null
        from operation in path.Value.Operations ?? []
        select new PathOperation(path.Key, path.Value, operation.Key.Method, operation.Value);

    /// <summary>The addresses of the document, of its paths and of its operations: each may give its own.</summary>
    private static List<string> Addresses(OpenApiDocument api) =>
    [
        .. (api.Servers ?? [])
            .Concat(api.Paths.Values.SelectMany(item => item?.Servers ?? []))
            .Concat(OperationsOf(api).SelectMany(found => found.Operation.Servers ?? []))
            .Select(Address)
            .Distinct(),
    ];

    private static string Address(OpenApiServer? server) => (server?.Variables ?? new Dictionary<string, OpenApiServerVariable>())
        .Aggregate(server?.Url ?? string.Empty, (address, variable) => address.Replace("{" + variable.Key + "}", variable.Value?.Default, StringComparison.Ordinal));

    private static CallableOperation Operation(PathOperation found, OperationAccess access, IReadOnlyDictionary<string, IReadOnlyList<string>> expectedErrors)
    {
        var (path, item, method, operation) = found;
        var parameters = (item.Parameters ?? []).Concat(operation.Parameters ?? []).Select(parameter => parameter?.Name).OfType<string>();
        return new CallableOperation(
            new OperationTerms(
                new OperationCall(new OperationRoute(method, path), new OperationInput(operation.RequestBody is not null, [.. parameters])),
                new OperationStanding(access, operation.Deprecated)),
            new OperationAnswers(
                new DeclaredAnswers([.. (operation.Responses ?? []).Where(response => response.Value is not null).Select(Answer)]),
                expectedErrors.GetValueOrDefault(new OperationKey(method + " " + path).Value, [])));
    }

    private static DeclaredAnswer Answer(KeyValuePair<string, IOpenApiResponse> response) => new(
        new AnswerStatus(response.Key),
        new AnswerContent(new AnswerBody([.. MediaTypes.Of(response.Value).Select(Described)]), new AnswerSigns([.. response.Value.Headers?.Keys ?? []], response.Value.Links?.Count > 0)));

    private static DescribedBody Described(KeyValuePair<string, IOpenApiMediaType> content) =>
        new(new MediaType(content.Key), content.Value.Schema is { } schema ? new BodySchema((schema as OpenApiSchemaReference)?.Reference.Id) : null);
}

/// <summary>An operation where the contract declares it.</summary>
internal sealed record PathOperation(string Path, IOpenApiPathItem Item, string Method, OpenApiOperation Operation);
