using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>The contents of the requests and of the responses of an OpenAPI contract, by media type, a shared one read wherever it is used.</summary>
internal static class MediaTypes
{
    /// <summary>How a request body is named among the parts of an operation.</summary>
    internal const string RequestBody = "requestBody";

    /// <summary>The responses of an operation the contract writes, each with its status.</summary>
    internal static IEnumerable<KeyValuePair<string, IOpenApiResponse>> ResponsesOf(OpenApiOperation operation) =>
        operation.Responses?.Where(response => response.Value is not null) ?? [];

    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Of(IOpenApiRequestBody? body) => Written(body?.Content);

    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Of(IOpenApiResponse response) => Written(response.Content);

    /// <summary>The contents the contract writes: a media type followed by nothing is one that says nothing.</summary>
    private static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Written(IDictionary<string, IOpenApiMediaType>? contents) =>
        contents?.Select(content => KeyValuePair.Create(content.Key, (IOpenApiMediaType?)content.Value ?? new OpenApiMediaType())) ?? [];
}
