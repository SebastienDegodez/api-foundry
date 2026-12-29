using Foundry.Application.Design.Published;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.OpenApi;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Reads with Microsoft.OpenApi what an Arazzo workflow needs from an OpenAPI 3.x contract (Anti-Corruption Layer, E3.2,
/// E3.4): each operation's key, <c>operationId</c> and declared parameters, its first <c>2xx</c> status, the enumerated
/// top-level properties of that success body, the <c>links</c> of that success response (by <c>operationId</c> or local
/// <c>operationRef</c>) and its named examples with the scalar values of their parameters and success body by JSON pointer.
/// The contract passes <see cref="ContractGuard"/> first, as for <see cref="OpenApiContractReader"/>: anything but one
/// OpenAPI 3.x document is <see cref="Application.Design.ContractNotSupportedException"/>. A hostile contract is
/// bounded: <see cref="MostOperations"/> operations, <see cref="MostExamples"/> examples an operation,
/// <see cref="MostScalars"/> scalars an example read to depth <see cref="Deepest"/>, <see cref="MostLinks"/> links of
/// <see cref="MostLinks"/> parameters, <see cref="MostFields"/> enumerated fields of <see cref="MostValues"/> values;
/// anything past is not read. Operations come in the order the contract writes them.
/// </summary>
internal sealed partial class OpenApiWorkflowContracts : IWorkflowContractsGateway
{
    internal const int MostOperations = 500;
    internal const int MostExamples = 50;
    internal const int MostScalars = 200;
    internal const int Deepest = 16;
    internal const int MostLinks = 20;
    internal const int MostFields = 200;
    internal const int MostValues = 100;
    private const int LongestName = 64;
    private const string LocalPaths = "#/paths/";
    private const string JsonMedia = "application/json";

    /// <summary>A pure reading in memory, answered as completed.</summary>
    public ValueTask<WorkflowContract> ReadAsync(ContractDocument contract, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Read(contract));

    private static WorkflowContract Read(ContractDocument contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        var api = OpenApiContractReader.Parsed(contract, ContractGuard.Guarded(contract));
        return new WorkflowContract(Source(api, contract), new WorkflowOperations([.. Operations(api)]));
    }

    /// <summary><c>order-api</c> and <c>../order-api-1.3.yaml</c>, in plain ASCII.</summary>
    private static WorkflowSource Source(OpenApiDocument api, ContractDocument contract)
    {
        var name = Plain(NotNameCharacters().Replace((api.Info?.Title ?? string.Empty).ToLowerInvariant(), "-"));
        var file = Plain(NotFileCharacters().Replace(contract.Name[(contract.Name.LastIndexOf('/') + 1)..], "-"));
        return new WorkflowSource(name.Length == 0 ? "contract" : name, "../" + (file.Length == 0 ? "contract.yaml" : file));
    }

    private static string Plain(string dashed)
    {
        var plain = dashed.Trim('-');
        return plain[..Math.Min(LongestName, plain.Length)];
    }

    private static IEnumerable<WorkflowOperation> Operations(OpenApiDocument api) =>
        (api.Paths ?? [])
            .Where(path => path.Value is not null)
            .SelectMany(path => (path.Value.Operations ?? []).Where(operation => operation.Value is not null)
                .Select(operation => Operation(path.Key, path.Value, operation.Key, operation.Value)))
            .Take(MostOperations);

    private static WorkflowOperation Operation(string path, IOpenApiPathItem item, HttpMethod method, OpenApiOperation operation)
    {
        var parameters = Parameters(item, operation);
        var success = Success(operation);
        var body = success is { } response ? Media(response.Value) : null;
        return new WorkflowOperation(
            new OperationKey(method.Method.ToUpperInvariant() + " " + path),
            new OperationFacts(
                new OperationAddress(operation.OperationId, new DeclaredParameters([.. parameters.Select(Declared).OfType<DeclaredParameter>()])),
                new OperationBehaviour(
                    new OperationAnswer(
                        success is { } status ? new SuccessStatus(int.Parse(status.Key, System.Globalization.CultureInfo.InvariantCulture)) : null,
                        new AnswerTerms(
                            new EnumeratedFields([.. body is null ? [] : Fields(body)]),
                            new ContractLinks([.. success is { } linked ? Links(linked.Value) : []]))),
                    new NamedExamples([.. body is null ? [] : Examples(body, parameters)]))));
    }

    /// <summary>The path's parameters, then the operation's, the operation's winning by name and place.</summary>
    private static List<IOpenApiParameter> Parameters(IOpenApiPathItem item, OpenApiOperation operation)
    {
        var parameters = new OrderedDictionary<string, IOpenApiParameter>(StringComparer.Ordinal);
        foreach (var parameter in (item.Parameters ?? []).Concat(operation.Parameters ?? [])
                     .Where(parameter => parameter is { Name: not null, In: not null }).Take(MostFields))
        {
            parameters[parameter.In + " " + parameter.Name] = parameter;
        }

        return [.. parameters.Values];
    }

    private static DeclaredParameter? Declared(IOpenApiParameter parameter) => parameter.In switch
    {
        ParameterLocation.Path => new DeclaredParameter(parameter.Name!, ParameterPlace.Path),
        ParameterLocation.Query => new DeclaredParameter(parameter.Name!, ParameterPlace.Query),
        ParameterLocation.Header => new DeclaredParameter(parameter.Name!, ParameterPlace.Header),
        ParameterLocation.Cookie => new DeclaredParameter(parameter.Name!, ParameterPlace.Cookie),
        _ => null,
    };

    /// <summary>The first <c>2xx</c> response by status.</summary>
    private static KeyValuePair<string, IOpenApiResponse>? Success(OpenApiOperation operation) =>
        (operation.Responses ?? [])
            .Where(response => response.Key is not null && SuccessCode().IsMatch(response.Key) && response.Value is not null)
            .OrderBy(response => response.Key, StringComparer.Ordinal)
            .Select(response => (KeyValuePair<string, IOpenApiResponse>?)response)
            .FirstOrDefault();

    private static IOpenApiMediaType? Media(IOpenApiResponse response) =>
        response.Content is not { } content ? null
        : content.TryGetValue(JsonMedia, out var json) && json is not null ? json
        : content.Values.FirstOrDefault(media => media is not null);

    private static IEnumerable<EnumeratedField> Fields(IOpenApiMediaType media) =>
        (media.Schema?.Properties ?? new Dictionary<string, IOpenApiSchema>())
            .Where(property => property.Value?.Enum is not null)
            .Take(MostFields)
            .Select(property => new EnumeratedField(property.Key, [.. property.Value.Enum!.Where(value => !IsNull(value)).Take(MostValues).Select(ValueText)]));

    private static IEnumerable<ContractLink> Links(IOpenApiResponse response) =>
        (response.Links ?? new Dictionary<string, IOpenApiLink>()).Values
            .Where(link => link is not null)
            .Take(MostLinks)
            .Select(link => new ContractLink(
                Target(link),
                [
                    .. (link.Parameters ?? new Dictionary<string, RuntimeExpressionAnyWrapper>())
                        .Where(parameter => parameter.Key is not null && Expression(parameter.Value) is not null)
                        .Take(MostLinks)
                        .Select(parameter => new LinkParameter(parameter.Key, Expression(parameter.Value)!)),
                ]));

    /// <summary>A runtime expression as written, or a constant as its text.</summary>
    private static string? Expression(RuntimeExpressionAnyWrapper? value) =>
        value?.Expression?.Expression ?? (value?.Any is { } constant && !IsNull(constant) ? ValueText(constant) : null);

    /// <summary>By <c>operationId</c>, or by a local <c>operationRef</c>: <c>#/paths/~1orders~1{orderId}/get</c>.</summary>
    private static LinkTarget Target(IOpenApiLink link)
    {
        var reference = link.OperationRef;
        var method = reference?.LastIndexOf('/') ?? -1;
        var operation = reference is not null && reference.StartsWith(LocalPaths, StringComparison.Ordinal) && method > LocalPaths.Length
            ? new OperationKey(reference[(method + 1)..].ToUpperInvariant() + " "
                + reference[LocalPaths.Length..method].Replace("~1", "/", StringComparison.Ordinal).Replace("~0", "~", StringComparison.Ordinal))
            : null;
        return new LinkTarget(link.OperationId, operation);
    }

    private static IEnumerable<NamedExample> Examples(IOpenApiMediaType media, List<IOpenApiParameter> parameters) =>
        (media.Examples ?? new Dictionary<string, IOpenApiExample>())
            .Where(example => example.Key is not null && example.Value is not null)
            .Take(MostExamples)
            .Select(example => new NamedExample(example.Key, new ExampleScalars(ParameterValues(example.Key, parameters), Body(example.Value))));

    /// <summary>The scalar value each parameter declares under the example's name.</summary>
    private static OrderedDictionary<string, string> ParameterValues(string name, List<IOpenApiParameter> parameters)
    {
        var values = new OrderedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var parameter in parameters)
        {
            if (parameter.Examples is { } examples && examples.TryGetValue(name, out var example) && example?.Value is JsonValue value && !IsNull(value))
            {
                values[parameter.Name!] = ValueText(value);
            }
        }

        return values;
    }

    private static OrderedDictionary<string, string> Body(IOpenApiExample example)
    {
        var scalars = new OrderedDictionary<string, string>(StringComparer.Ordinal);
        if (example.Value is { } tree && !IsNull(tree))
        {
            Flatten(string.Empty, tree, 0, scalars);
        }

        return scalars;
    }

    /// <summary>The scalars of the example by JSON pointer, in document order, the first <see cref="MostScalars"/> down to <see cref="Deepest"/>.</summary>
    private static void Flatten(string pointer, JsonNode? node, int depth, OrderedDictionary<string, string> scalars)
    {
        if (scalars.Count >= MostScalars || depth > Deepest)
        {
            return;
        }

        switch (node)
        {
            case JsonArray items:
                for (var index = 0; index < items.Count && scalars.Count < MostScalars; index++)
                {
                    Flatten(pointer + "/" + index, items[index], depth + 1, scalars);
                }

                return;
            case JsonObject fields:
                foreach (var field in fields.TakeWhile(_ => scalars.Count < MostScalars))
                {
                    Flatten(pointer + "/" + field.Key.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal), field.Value, depth + 1, scalars);
                }

                return;
            default:
                scalars[pointer] = ScalarText(node);
                return;
        }
    }

    private static bool IsNull(JsonNode? node) => node is null || JsonNullSentinel.IsJsonNullSentinel(node);

    /// <summary>A scalar as text: a string as it is, <c>null</c> for null, any other value as JSON writes it.</summary>
    private static string ScalarText(JsonNode? node) => IsNull(node) ? "null" : ValueText(node!);

    private static string ValueText(JsonNode node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : WrittenNulls.In(node)!.ToJsonString();

    [GeneratedRegex(@"\A2[0-9][0-9]\z")]
    private static partial Regex SuccessCode();

    [GeneratedRegex("[^a-z0-9_]+")]
    private static partial Regex NotNameCharacters();

    [GeneratedRegex("[^A-Za-z0-9._]+")]
    private static partial Regex NotFileCharacters();
}
