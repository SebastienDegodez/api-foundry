using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>The contents of the requests and of the responses of an OpenAPI contract, by media type, a shared one read wherever it is used.</summary>
internal static class MediaTypes
{
    /// <summary>The contents of the responses of an operation that are of interest.</summary>
    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> OfResponses(OpenApiOperation operation, Func<IOpenApiResponse, bool> read) =>
        operation.Responses?.Values.OfType<IOpenApiResponse>().Where(read).SelectMany(Of) ?? [];

    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Of(IOpenApiRequestBody? body) => Written(body?.Content);

    internal static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Of(IOpenApiResponse response) => Written(response.Content);

    /// <summary>Whether its text is JSON, so that a schema judges it: <c>application/json</c>, a type ending in <c>+json</c>, or any type at all (<c>*/*</c>), as the generators write it.</summary>
    internal static bool IsJson(string mediaType)
    {
        var name = mediaType.Split(';')[0].Trim();
        return name is "*/*" or "application/*" || name.EndsWith("/json", StringComparison.OrdinalIgnoreCase) || name.EndsWith("+json", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The contents the contract writes: a media type followed by nothing is one that says nothing.</summary>
    private static IEnumerable<KeyValuePair<string, IOpenApiMediaType>> Written(IDictionary<string, IOpenApiMediaType>? contents) =>
        contents?.Select(content => KeyValuePair.Create(content.Key, (IOpenApiMediaType?)content.Value ?? new OpenApiMediaType())) ?? [];
}
