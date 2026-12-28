using System.Text.RegularExpressions;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.SharedKernel;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// How the operations of an OpenAPI contract are called and what they answer, a shared parameter, body or response read as if
/// it were written in the operation. An operation several paths share is read once: a small contract may refer to a large path
/// item thousands of times. The errors each operation is expected to declare are given, by operation.
/// </summary>
internal sealed partial class DeclaredCalls
{
    /// <summary>What is read of an address and of the value of a variable: far beyond a scheme and a host, never what a trapped contract makes of them.</summary>
    private const int AddressLength = 300;

    private readonly OpenApiDocument api;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> expectedErrors;
    private readonly DeclaredLoads loads = new();
    private readonly Dictionary<OpenApiOperation, ReadOperation> read = new(ReferenceEqualityComparer.Instance);

    private DeclaredCalls(OpenApiDocument api, IReadOnlyDictionary<string, IReadOnlyList<string>> expectedErrors)
    {
        this.api = api;
        this.expectedErrors = expectedErrors;
    }

    internal static ContractCalls Of(OpenApiDocument api, IReadOnlyDictionary<string, IReadOnlyList<string>> expectedErrors)
    {
        var calls = new DeclaredCalls(api, expectedErrors);
        return new ContractCalls(
            new ContractEntry(new ServerAddresses(Addresses(api)), DeclaredAccess.SchemesOf(api)),
            new CallableOperations([.. OperationsOf(api).Select(calls.Operation)]));
    }

    /// <summary>The operations of a contract, each with its path.</summary>
    internal static IEnumerable<PathOperation> OperationsOf(OpenApiDocument api) =>
        from path in api.Paths
        where path.Value is not null
        from operation in path.Value.Operations ?? []
        select new PathOperation(path.Key, path.Value, operation.Key.Method, operation.Value);

    /// <summary>The addresses of the document, of its paths and of its operations: each may give its own.</summary>
    private static List<ServerAddress> Addresses(OpenApiDocument api) =>
    [
        .. (api.Servers ?? [])
            .Concat(api.Paths.Values.SelectMany(item => item?.Servers ?? []))
            .Concat(OperationsOf(api).SelectMany(found => found.Operation.Servers ?? []))
            .Distinct()
            .Select(server => new ServerAddress(Address(server), !string.IsNullOrWhiteSpace(server?.Description)))
            .Distinct(),
    ];

    /// <summary>The address, each variable replaced once by its default value, whatever that value names; one without default stays as it is written.</summary>
    private static string Address(OpenApiServer? server) => Variable().Replace(
        Start(server?.Url ?? string.Empty),
        variable => server?.Variables?.TryGetValue(variable.Groups[1].Value, out var declared) is true && declared?.Default is { } value ? Start(value) : variable.Value);

    private static string Start(string text) => text[..Math.Min(text.Length, AddressLength)];

    private CallableOperation Operation(PathOperation found)
    {
        if (!read.TryGetValue(found.Operation, out var known))
        {
            known = Read(found);
            read.Add(found.Operation, known);
        }

        return new CallableOperation(
            new OperationTerms(new OperationCall(new OperationRoute(found.Method, found.Path), known.Input), known.Standing),
            new OperationAnswers(known.Answers, expectedErrors.GetValueOrDefault(new OperationKey(found.Name).Value, [])));
    }

    private ReadOperation Read(PathOperation found)
    {
        var operation = found.Operation;
        return new ReadOperation(
            new OperationInput(loads.Sent(operation.RequestBody), [.. Parameters(found)]),
            new OperationStanding(DeclaredAccess.Of(operation, api), operation.Deprecated),
            new DeclaredAnswers([.. (operation.Responses ?? []).Where(response => response.Value is not null).Select(Answer)]));
    }

    /// <summary>The parameters of an operation, those of the path aside; one it declares again replaces the one all the operations of the path share.</summary>
    private static IEnumerable<CallParameter> Parameters(PathOperation found) =>
        from parameter in (found.Operation.Parameters ?? []).Concat(found.Item.Parameters ?? []).Where(parameter => parameter is not null).DistinctBy(parameter => (parameter.Name, parameter.In))
        where parameter.In is not ParameterLocation.Path
        let name = parameter.Name
        where name is not null
        select new CallParameter(name, DeclaredLoads.Maximum(parameter));

    private DeclaredAnswer Answer(KeyValuePair<string, IOpenApiResponse> response) => new(
        new AnswerStatus(response.Key),
        new AnswerContent(BodyOf(response.Value), new AnswerSigns([.. response.Value.Headers?.Keys ?? []], response.Value.Links?.Count > 0)));

    /// <summary>The body of a response; one the contract refers to and does not hold may be anything, and nothing describes it.</summary>
    private AnswerBody BodyOf(IOpenApiResponse response) => response is OpenApiResponseReference { Target: null }
        ? new AnswerBody([new DescribedBody(new MediaType("*/*"), null)])
        : new AnswerBody([.. MediaTypes.Of(response).Select(Described)]);

    private DescribedBody Described(KeyValuePair<string, IOpenApiMediaType> content) =>
        new(new MediaType(content.Key), DeclaredFields.SaysNothing(content.Value.Schema) ? null : new BodySchema((content.Value.Schema as OpenApiSchemaReference)?.Reference.Id, loads.Rows(content.Value)));

    [GeneratedRegex(@"\{([^{}]+)\}")]
    private static partial Regex Variable();

    /// <summary>What an operation declares, whatever the path that leads to it.</summary>
    private sealed record ReadOperation(OperationInput Input, OperationStanding Standing, DeclaredAnswers Answers);
}

/// <summary>An operation where the contract declares it.</summary>
internal sealed record PathOperation(string Path, IOpenApiPathItem Item, string Method, OpenApiOperation Operation)
{
    /// <summary>As a person names it: <c>POST /claims</c>.</summary>
    internal string Name { get; } = Method + " " + Path;
}
