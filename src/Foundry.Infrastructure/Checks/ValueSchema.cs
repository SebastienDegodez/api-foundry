using Foundry.Infrastructure.Yaml;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The schema the contract gives the root of an edited value (E5.5), in the item's operation: its request body, the response
/// of the example's status (that status, else its range <c>4XX</c>, else <c>default</c>; the first success when the example
/// tells no status), or one parameter or header of the operation or of its path; and whether that root is required. The edited value is
/// checked inside this root, so that <c>oneOf</c>, <c>anyOf</c> and <c>allOf</c> hold it as they hold the whole example.
/// </summary>
internal sealed record ValueSchema(IOpenApiSchema Schema, bool Required)
{
    private const string Json = "application/json";
    private const string Default = "default";

    /// <summary>The schema of the place's root, if the contract gives one.</summary>
    internal static ValueSchema? Root(OpenApiDocument api, string operation, ValuePlace place, string? status)
    {
        var (item, found) = Operation(api, operation);
        return item is null || found is null ? null : place.Kind switch
        {
            "request.body" or MessagePayload.Place => found.RequestBody is { } body ? Body(body.Content, body.Required) : null,
            "response.body" => Response(found.Responses, status) is { } response ? Body(response.Content, true) : null,
            "request.parameters" => Parameter(Parameters(item, found).Where(parameter => parameter.In != ParameterLocation.Header), place.Parameter, StringComparison.Ordinal),
            "request.headers" or "eventMessage.headers" => Parameter(Parameters(item, found).Where(parameter => parameter.In == ParameterLocation.Header), place.Parameter, StringComparison.OrdinalIgnoreCase),
            _ => null,
        };
    }

    /// <summary>The schemas of the bodies of every operation: the one its request sends and those its responses answer, as <see cref="Root"/> gives them.</summary>
    internal static IReadOnlyList<IOpenApiSchema> Bodies(OpenApiDocument api) =>
        [.. (api.Paths ?? []).Values.SelectMany(item => item.Operations ?? []).Select(entry => entry.Value).SelectMany(found => (found.Responses ?? []).Values
                .Select(response => Body(response.Content, true)).Append(Body(found.RequestBody?.Content, true)))
            .OfType<ValueSchema>().Select(body => body.Schema).Distinct<IOpenApiSchema>(ReferenceEqualityComparer.Instance)];

    /// <summary>The media types of the operation's request body, none when it has no body or the contract no such operation.</summary>
    internal static IReadOnlyList<string> RequestMediaTypes(OpenApiDocument api, string operation) =>
        [.. Operation(api, operation).Found?.RequestBody?.Content?.Keys ?? []];

    /// <summary>The headers a request of the operation declares, each with its schema.</summary>
    internal static IEnumerable<(string Name, ValueSchema Value)> Headers(OpenApiDocument api, string operation) =>
        Operation(api, operation) is ({ } item, { } found)
            ? Parameters(item, found).Where(parameter => parameter is { In: ParameterLocation.Header, Name: not null, Schema: not null })
                .Select(parameter => (parameter.Name!, new ValueSchema(parameter.Schema!, parameter.Required)))
            : [];

    /// <summary>The path item and the operation of <c>&lt;VERB&gt; &lt;path&gt;</c>, each none when the contract does not declare it.</summary>
    private static (IOpenApiPathItem? Item, OpenApiOperation? Found) Operation(OpenApiDocument api, string operation)
    {
        var space = operation.IndexOf(' ', StringComparison.Ordinal);
        if (space < 0 || api.Paths is null || !api.Paths.TryGetValue(operation[(space + 1)..], out var item) || item.Operations is null)
        {
            return (null, null);
        }

        var verb = operation[..space];
        return (item, item.Operations.FirstOrDefault(entry => string.Equals(entry.Key.Method, verb, StringComparison.OrdinalIgnoreCase)).Value);
    }

    private static IEnumerable<IOpenApiParameter> Parameters(IOpenApiPathItem item, OpenApiOperation found) => (found.Parameters ?? []).Concat(item.Parameters ?? []);

    private static ValueSchema? Parameter(IEnumerable<IOpenApiParameter> parameters, string name, StringComparison comparison) =>
        parameters.FirstOrDefault(parameter => string.Equals(parameter.Name, name, comparison)) is { Schema: { } schema } parameter
            ? new ValueSchema(schema, parameter.Required)
            : null;

    private static ValueSchema? Body(IDictionary<string, IOpenApiMediaType>? content, bool required)
    {
        var media = content is null ? [] : (content.TryGetValue(Json, out var json) ? [json] : Array.Empty<IOpenApiMediaType>()).Concat(content.Values);
        return media.FirstOrDefault(type => type.Schema is not null) is { Schema: { } schema } ? new ValueSchema(schema, required) : null;
    }

    /// <summary>The response of that status, of its range, or the default one; without status, the first success, else the first response.</summary>
    private static IOpenApiResponse? Response(OpenApiResponses? responses, string? status)
    {
        if (responses is null || responses.Count == 0)
        {
            return null;
        }

        if (status is { Length: > 0 } code)
        {
            return new[] { code, code[0] + "XX", code[0] + "xx", Default }
                .Select(key => responses.TryGetValue(key, out var response) ? response : null)
                .FirstOrDefault(response => response is not null);
        }

        return responses.FirstOrDefault(entry => entry.Key.StartsWith('2')).Value ?? responses.First().Value;
    }
}
