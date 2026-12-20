using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The « public » view of the catalogue as one JSON document (A5.2), the same in the file and in the database of the state. A
/// document it cannot read (written by a later version) counts as no public view and is reported: the next projection
/// writes it again, and meanwhile no API is readable without signing in.
/// </summary>
internal static class PublicCatalogueDocument
{
    internal static string TextOf(PublicCatalogueView view) => JsonSerializer.Serialize(view, PublicCatalogueJson.Default.PublicCatalogueView);

    internal static PublicCatalogueView? Of(string document, Action<string> skipped)
    {
        try
        {
            return JsonSerializer.Deserialize(document, PublicCatalogueJson.Default.PublicCatalogueView);
        }
        catch (JsonException)
        {
            skipped("a public view of the catalogue that cannot be read");
            return null;
        }
    }
}

/// <summary>The JSON of the public view, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(PublicCatalogueView))]
internal sealed partial class PublicCatalogueJson : JsonSerializerContext;
