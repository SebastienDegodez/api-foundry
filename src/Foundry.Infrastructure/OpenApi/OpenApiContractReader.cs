using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace Foundry.Infrastructure.OpenApi;

/// <summary>
/// Reads an OpenAPI 3.0 or 3.1 document with Microsoft.OpenApi and translates it into the design's own contract model
/// (Anti-Corruption Layer). The root field decides first: only <c>openapi: 3.x</c> passes; AsyncAPI, Swagger 2.0, a text
/// that is no YAML or JSON and any other document are refused with <see cref="ContractNotSupportedException"/> (E1.11), and
/// so is a document that is hostile (see <see cref="ContractGuard"/>). Local references are resolved by the library, never
/// an external one: the library is given no base address, no HTTP client and told to load nothing.
/// </summary>
public sealed class OpenApiContractReader : IContractReaderGateway
{
    /// <summary>The contract the document holds, translated in memory.</summary>
    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Translated(document));

    private static RestContract Translated(ContractDocument document)
    {
        var guarded = ContractGuard.Guarded(document);
        var api = Parsed(document, guarded);
        var info = api.Info;
        if (string.IsNullOrWhiteSpace(info?.Title) || string.IsNullOrWhiteSpace(info.Version))
        {
            throw new ContractNotSupportedException(document.Name);
        }

        try
        {
            return new RestContract(
                ApiIdentity.Of(info.Title, info.Version),
                new ContractPaths(new ContractOperations(Operations(api, new OpenApiSchemas()), Credentials(api))));
        }
        catch (Exception unreadable) when (unreadable is OpenApiSchemas.TooLargeException or InvalidOperationException)
        {
            throw new ContractNotSupportedException(document.Name);
        }
    }

    /// <summary>The document the library reads from the guarded text; a refusal when it reads none.</summary>
    internal static OpenApiDocument Parsed(ContractDocument document, string text)
    {
        var settings = new OpenApiReaderSettings { LoadExternalRefs = false };
        settings.AddYamlReader();
        try
        {
            return OpenApiDocument.Parse(text, "yaml", settings).Document ?? throw new ContractNotSupportedException(document.Name);
        }
        catch (Exception unreadable) when (unreadable is not ContractNotSupportedException)
        {
            throw new ContractNotSupportedException(document.Name);
        }
    }

    private static List<ContractOperation> Operations(OpenApiDocument api, OpenApiSchemas schemas) =>
    [
        .. (api.Paths ?? []).SelectMany(path => (path.Value.Operations ?? []).Select(operation => Operation(path.Key, path.Value, operation, schemas))),
    ];

    /// <summary>The credential each secured operation requires, by operation key (#626).</summary>
    private static Dictionary<OperationKey, RequiredCredential> Credentials(OpenApiDocument api) =>
        (api.Paths ?? []).SelectMany(path => (path.Value.Operations ?? [])
                .Select(operation => (Key: Key(path.Key, operation.Key), Credential: Credential(operation.Value.Security ?? api.Security ?? []))))
            .Where(secured => secured.Credential is not null)
            .GroupBy(secured => secured.Key)
            .ToDictionary(secured => secured.Key, secured => secured.First().Credential!);

    private static OperationKey Key(string path, HttpMethod method) => new(method.Method.ToUpperInvariant() + " " + path);

    private static ContractOperation Operation(string path, IOpenApiPathItem item, KeyValuePair<HttpMethod, OpenApiOperation> operation, OpenApiSchemas schemas) =>
        new(
            Key(path, operation.Key),
            new OperationSpecification(
                schemas.Request(item.Parameters, operation.Value.Parameters, operation.Value.RequestBody),
                schemas.Responses(operation.Value.Responses)));

    /// <summary>
    /// The header the first scheme of the security requirements carries the credential in; none without a requirement, with
    /// an empty one (an anonymous call is accepted), or when no scheme sends a header (an API key in the query, mutual TLS).
    /// </summary>
    private static RequiredCredential? Credential(IList<OpenApiSecurityRequirement> requirements) =>
        requirements.Count == 0 || requirements.Any(requirement => requirement.Count == 0)
            ? null
            : requirements.SelectMany(requirement => requirement.Keys).Select(Header).OfType<string>().Select(header => new RequiredCredential(header)).FirstOrDefault();

    private static string? Header(OpenApiSecuritySchemeReference scheme) => scheme.Type switch
    {
        SecuritySchemeType.Http or SecuritySchemeType.OAuth2 or SecuritySchemeType.OpenIdConnect => "Authorization",
        SecuritySchemeType.ApiKey when scheme.In == ParameterLocation.Header => scheme.Name,
        _ => null,
    };
}
