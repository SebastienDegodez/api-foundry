using Foundry.Domain.ContractScores;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>What an OpenAPI contract declares of the access to its operations: its security schemes, and what each operation requires of them.</summary>
internal static class DeclaredAccess
{
    internal static AccessSchemes SchemesOf(OpenApiDocument api) =>
        new([.. (api.Components?.SecuritySchemes?.Values ?? []).OfType<IOpenApiSecurityScheme>().Select(Scheme)]);

    /// <summary>
    /// The requirements of the operation, else those of the document. They tell its access when each scheme they name is
    /// declared; an operation that writes an empty list says it is public, a contract that writes nothing says nothing.
    /// </summary>
    internal static OperationAccess Of(OpenApiOperation operation, OpenApiDocument api)
    {
        var required = operation.Security ?? api.Security ?? [];
        var schemes = required.SelectMany(requirement => requirement).ToList();
        var protectedByOAuth = schemes.Where(scheme => scheme.Key.Type is SecuritySchemeType.OAuth2 or SecuritySchemeType.OpenIdConnect).ToList();
        return new OperationAccess(
            operation.Security is [] || (required.Count > 0 && schemes.TrueForAll(scheme => scheme.Key.Target is not null)),
            protectedByOAuth.Count > 0 ? [.. protectedByOAuth.SelectMany(scheme => scheme.Value)] : null);
    }

    private static AccessScheme Scheme(IOpenApiSecurityScheme scheme) =>
        new(scheme.Type is SecuritySchemeType.ApiKey && scheme.In is ParameterLocation.Query ? "query" : null, [.. Flows(scheme.Flows)]);

    private static IEnumerable<string> Flows(OpenApiOAuthFlows? flows)
    {
        (string Name, OpenApiOAuthFlow? Flow)[] all =
        [
            ("implicit", flows?.Implicit),
            ("password", flows?.Password),
            ("clientCredentials", flows?.ClientCredentials),
            ("authorizationCode", flows?.AuthorizationCode),
        ];
        return all.Where(flow => flow.Flow is not null).Select(flow => flow.Name);
    }
}
