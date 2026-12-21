using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The view of the catalogue of a partner company as one JSON document (FR-601), the same in the file and in the database of
/// the state: the company and, for each API open to it, its name, its version and the instant of the pass that verified it,
/// nothing else. A document that cannot be read counts as no view and is reported: the next pass writes it again.
/// </summary>
internal static class PartnerCatalogueDocuments
{
    /// <summary>The document of this view.</summary>
    internal static byte[] DocumentOf(PartnerCatalogue catalogue) => JsonSerializer.SerializeToUtf8Bytes(new StoredPartnerCatalogue(
        catalogue.Company.Value,
        [.. catalogue.Apis.Select(api => new StoredPartnerApi(api.Api.Name.Value, api.Api.Version.Value, StoreFiles.InstantText(api.VerifiedAt)))]),
        StoredPartnerCatalogueJson.Default.StoredPartnerCatalogue);

    /// <summary>The view this document holds, when it is that of <paramref name="company"/>; none when it cannot be read, reported to <paramref name="skipped"/>.</summary>
    internal static PartnerCatalogue? CatalogueOf(ReadOnlySpan<byte> document, PartnerCompanyId company, Action<string> skipped)
    {
        try
        {
            var stored = JsonSerializer.Deserialize(document, StoredPartnerCatalogueJson.Default.StoredPartnerCatalogue);
            if (stored is not { Company: not null, Apis: not null } || stored.Company != company.Value
                || stored.Apis.Any(api => api is not { Name.Length: > 0, Version.Length: > 0, VerifiedAt: not null }))
            {
                return Skipped(skipped);
            }

            return PartnerCatalogue.Of(company, stored.Apis.Select(api => new PartnerApi(ApiIdentity.Of(api.Name, api.Version), StoreFiles.Instant(api.VerifiedAt))));
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException)
        {
            return Skipped(skipped);
        }
    }

    private static PartnerCatalogue? Skipped(Action<string> skipped)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped("Ignored the view of a partner company that cannot be read");
        return null;
    }
}

/// <summary>The view of a partner company as stored. Additions only.</summary>
internal sealed record StoredPartnerCatalogue(string Company, IReadOnlyList<StoredPartnerApi> Apis);

/// <summary>An API of the view of a partner company as stored.</summary>
internal sealed record StoredPartnerApi(string Name, string Version, string VerifiedAt);

/// <summary>The JSON of a view, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(StoredPartnerCatalogue))]
internal sealed partial class StoredPartnerCatalogueJson : JsonSerializerContext;
