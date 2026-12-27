using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>What an OpenAPI contract gives beside its operations.</summary>
internal static class DeclaredExtras
{
    /// <summary>
    /// A contact one can write to or open, a name alone leads to nobody; the document the contract refers to; a licence or
    /// terms of use; the events, sent to an address given once (webhooks) or with a call (callbacks); and the schemas of JSON Schema,
    /// which OpenAPI follows since 3.1.
    /// </summary>
    internal static IReadOnlySet<ContractExtra> Of(OpenApiDocument api, OpenApiSpecVersion version, IEnumerable<OpenApiOperation> operations)
    {
        (ContractExtra Extra, bool Given)[] extras =
        [
            (ContractExtra.Contact, api.Info.Contact is { } contact && (IsGiven(contact.Url) || !string.IsNullOrWhiteSpace(contact.Email))),
            (ContractExtra.Guide, IsGiven(api.ExternalDocs?.Url)),
            (ContractExtra.Terms, IsGiven(api.Info.TermsOfService) || !string.IsNullOrWhiteSpace(api.Info.License?.Name)),
            (ContractExtra.Events, api.Webhooks?.Count > 0 || operations.Any(operation => operation.Callbacks?.Count > 0)),
            (ContractExtra.StandardSchemas, version is not OpenApiSpecVersion.OpenApi3_0),
        ];
        return extras.Where(extra => extra.Given).Select(extra => extra.Extra).ToHashSet();
    }

    private static bool IsGiven(Uri? link) => !string.IsNullOrWhiteSpace(link?.OriginalString);
}
