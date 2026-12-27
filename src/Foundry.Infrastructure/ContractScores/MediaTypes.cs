using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>The contents of the requests and of the responses of an OpenAPI contract, by media type, a shared one read wherever it is used.</summary>
internal static class MediaTypes
{
    /// <summary>The contents of the request of an operation, then of each of its responses.</summary>
    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> OfOperation(OpenApiOperation operation) =>
        [.. Of(operation.RequestBody), .. OfResponses(operation, _ => true)];

    /// <summary>The contents of the responses of an operation that are of interest.</summary>
    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> OfResponses(OpenApiOperation operation, Func<IOpenApiResponse, bool> read) =>
        operation.Responses?.Values.Where(read).SelectMany(Of) ?? [];

    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Of(IOpenApiRequestBody? body) => body?.Content?.AsEnumerable() ?? [];

    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Of(IOpenApiResponse response) => response.Content?.AsEnumerable() ?? [];
}
