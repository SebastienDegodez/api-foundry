using Foundry.Domain.ContractScores;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>What an OpenAPI contract gives beside its operations.</summary>
internal static class DeclaredExtras
{
    /// <summary>
    /// A contact one can write to or open, a name alone leads to nobody; the document the contract refers to; a licence or
    /// terms of use; and the events, sent to an address given once (webhooks) or with a call (callbacks).
    /// </summary>
    internal static IReadOnlySet<ContractExtra> Of(OpenApiDocument api, IEnumerable<OpenApiOperation> operations)
    {
        (ContractExtra Extra, bool Given)[] extras =
        [
            (ContractExtra.Contact, api.Info.Contact is { } contact && (contact.Url is not null || !string.IsNullOrWhiteSpace(contact.Email))),
            (ContractExtra.Guide, api.ExternalDocs?.Url is not null),
            (ContractExtra.Terms, api.Info.TermsOfService is not null || !string.IsNullOrWhiteSpace(api.Info.License?.Name)),
            (ContractExtra.Events, api.Webhooks?.Count > 0 || operations.Any(operation => operation.Callbacks?.Count > 0)),
        ];
        return extras.Where(extra => extra.Given).Select(extra => extra.Extra).ToHashSet();
    }
}
