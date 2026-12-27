using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>What an OpenAPI contract declares of the access to its operations: its security schemes, and what each operation requires of them.</summary>
internal static class DeclaredAccess
{
    internal static AccessSchemes SchemesOf(OpenApiDocument api) =>
        new([.. (api.Components?.SecuritySchemes ?? new Dictionary<string, IOpenApiSecurityScheme>()).Where(scheme => scheme.Value is not null).Select(scheme => Scheme(scheme.Key, scheme.Value))]);

    /// <summary>
    /// The requirements of the operation, else those of the document. They tell its access when each scheme they name is
    /// declared; an empty list says that the operation is public, a contract that writes nothing says nothing.
    /// </summary>
    internal static OperationAccess Of(OpenApiOperation operation, OpenApiDocument api)
    {
        var required = operation.Security ?? api.Security;
        var schemes = (required ?? []).SelectMany(requirement => requirement).ToList();
        var protectedByOAuth = schemes.Where(scheme => scheme.Key.Type is SecuritySchemeType.OAuth2 or SecuritySchemeType.OpenIdConnect).ToList();
        return new OperationAccess(
            required is not null && schemes.TrueForAll(scheme => scheme.Key.Target is not null),
            protectedByOAuth.Count > 0 ? [.. protectedByOAuth.SelectMany(scheme => scheme.Value)] : null);
    }

    private static AccessScheme Scheme(string name, IOpenApiSecurityScheme scheme) => new(
        new SchemeWording(name, !string.IsNullOrWhiteSpace(scheme.Description)),
        new AccessMechanism(scheme.Type is SecuritySchemeType.ApiKey && scheme.In is ParameterLocation.Query ? "query" : null, [.. Flows(scheme.Flows)]));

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
