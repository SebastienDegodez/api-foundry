using Foundry.Application.Design.Published;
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
internal sealed class OpenApiContractReader : IContractReaderGateway
{
    /// <summary>The headers a parameter never describes: OpenAPI ignores its definition.</summary>
    private static readonly string[] IgnoredHeaders = ["Accept", "Content-Type", "Authorization"];

    /// <summary>The contract the document holds, translated in memory.</summary>
    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Translated(document, api => CredentialHeaders(api, IgnoredHeaders)));

    /// <summary>The same for a document whose requests stand for messages: each header a message declares is its own.</summary>
    internal static RestContract Messages(ContractDocument document) => Translated(document, _ => new HashSet<string>());

    /// <summary>The same for a document whose requests stand for the calls of a GraphQL API or of a gRPC service: each value of an enumeration is a case of its own.</summary>
    internal static RestContract CallsByValue(ContractDocument document) => Translated(document, _ => new HashSet<string>(), eachValueApart: true);

    private static RestContract Translated(ContractDocument document, Func<OpenApiDocument, IReadOnlySet<string>> otherHeaders, bool eachValueApart = false)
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
                new ContractPaths(new ContractOperations(Operations(api, new OpenApiSchemas(otherHeaders(api), eachValueApart)))));
        }
        catch (Exception unreadable) when (unreadable is OpenApiSchemas.TooLargeException or InvalidOperationException)
        {
            throw new ContractNotSupportedException(document.Name);
        }
    }

    /// <summary>The document the library reads from the guarded text; a refusal when it reads none.</summary>
    internal static OpenApiDocument Parsed(ContractDocument document, string text) => ParsedWithVersion(document, text).Api;

    /// <summary>The same, with the version of OpenAPI the text says it follows.</summary>
    internal static (OpenApiDocument Api, OpenApiSpecVersion Version) ParsedWithVersion(ContractDocument document, string text)
    {
        var settings = new OpenApiReaderSettings { LoadExternalRefs = false };
        settings.AddYamlReader();
        try
        {
            var read = OpenApiDocument.Parse(text, "yaml", settings);
            return (read.Document ?? throw new ContractNotSupportedException(document.Name), read.Diagnostic?.SpecificationVersion ?? OpenApiSpecVersion.OpenApi3_0);
        }
        catch (Exception unreadable) when (unreadable is not ContractNotSupportedException)
        {
            throw new ContractNotSupportedException(document.Name);
        }
    }

    private static List<ContractOperation> Operations(OpenApiDocument api, OpenApiSchemas schemas) =>
    [
        .. (api.Paths ?? []).SelectMany(path => (path.Value.Operations ?? []).Select(operation =>
            Operation(path.Key, path.Value, operation, Credential(operation.Value.Security ?? api.Security ?? []), schemas))),
    ];

    private static ContractOperation Operation(
        string path, IOpenApiPathItem item, KeyValuePair<HttpMethod, OpenApiOperation> operation, RequiredCredential? credential, OpenApiSchemas schemas) =>
        new(
            new OperationKey(operation.Key.Method.ToUpperInvariant() + " " + path),
            new OperationSpecification(
                schemas.Request(item.Parameters, operation.Value.Parameters, operation.Value.RequestBody, credential),
                schemas.Responses(operation.Value.Responses)));

    /// <summary>
    /// The header the first scheme of the security requirements carries the credential in; none without a requirement, with
    /// an empty one (an anonymous call is accepted), or when no scheme sends a header (an API key in the query, mutual TLS).
    /// </summary>
    private static RequiredCredential? Credential(IList<OpenApiSecurityRequirement> requirements) =>
        requirements.Count == 0 || requirements.Any(requirement => requirement.Count == 0)
            ? null
            : requirements.SelectMany(requirement => requirement.Keys).Select(Header).OfType<string>().Select(header => new RequiredCredential(header)).FirstOrDefault();

    /// <summary>These headers and those the security schemes of the document carry an API key in, whatever the case, required by an operation or not.</summary>
    private static HashSet<string> CredentialHeaders(OpenApiDocument api, IEnumerable<string> ignored) =>
        new(
            ignored.Concat((api.Components?.SecuritySchemes?.Values ?? []).Where(scheme => scheme is { Type: SecuritySchemeType.ApiKey, In: ParameterLocation.Header })
                .Select(scheme => scheme.Name).OfType<string>()),
            StringComparer.OrdinalIgnoreCase);

    private static string? Header(OpenApiSecuritySchemeReference scheme) => scheme.Type switch
    {
        SecuritySchemeType.Http or SecuritySchemeType.OAuth2 or SecuritySchemeType.OpenIdConnect => "Authorization",
        SecuritySchemeType.ApiKey when scheme.In == ParameterLocation.Header => scheme.Name,
        _ => null,
    };
}
