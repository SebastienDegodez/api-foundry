using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.ContractScores;
using Foundry.Application.Design.Published;
using Foundry.Domain.ContractScores;
using Foundry.Domain.Design;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.OpenApi;
using Json.Schema;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// Reads what the score of a contract judges in an OpenAPI 3.x document (Anti-Corruption Layer), behind
/// <see cref="ContractGuard"/> as every contract: the words of its operations, its fields and parameters
/// (<see cref="DeclaredFields"/>) and the contents of the requests and responses of its operations, each with whether its schema
/// accepts one of its examples. No criterion is applied here. An example of a JSON content is judged as the bodies of a
/// delivery are (<see cref="ContractSchemas"/>): every example given must conform, and a schema the validator cannot evaluate proves none.
/// An example of any other media type is taken as given, no schema being able to judge it.
/// </summary>
internal sealed class OpenApiContractReadings : IContractReadingsGateway
{
    public ContractToScore? Read(string content)
    {
        var document = new ContractDocument("contract", content);
        try
        {
            return Read(OpenApiContractReader.Parsed(document, ContractGuard.Guarded(document)));
        }
        catch (ContractNotSupportedException)
        {
            return null;
        }
    }

    private static ContractToScore Read(OpenApiDocument api)
    {
        var operations = api.Paths.Values.Select(item => item.Operations).OfType<Dictionary<HttpMethod, OpenApiOperation>>().SelectMany(item => item.Values).ToList();
        var schemas = new ContractSchemas(api);
        return new ContractToScore(
            new ContractWording(api.Info.Description, new OperationWordings([.. operations.Select(Wording)])),
            new ContractExchanges(
                new ContractFields(DeclaredFields.Of(api)),
                new ContractContents([.. operations.SelectMany(MediaTypes.OfOperation).Select(media => Content(media.Key, media.Value, schemas))])));
    }

    private static OperationWording Wording(OpenApiOperation operation) =>
        new(operation.OperationId, string.IsNullOrWhiteSpace(operation.Summary) ? operation.Description : operation.Summary);

    /// <summary>A content that is not JSON (a file, a form) has no field to hide: one without a schema is not counted as one.</summary>
    private static ContractContent Content(string name, IOpenApiMediaType media, ContractSchemas schemas) =>
        new(media.Schema is not null || !IsJson(name), Examples(media) is { Count: > 0 } examples && (!IsJson(name) || Conform(examples, media.Schema, schemas)));

    private static bool IsJson(string mediaType) => mediaType.Contains("json", StringComparison.OrdinalIgnoreCase);

    /// <summary>The examples of a content: its own, else those of its schema.</summary>
    private static List<JsonNode?> Examples(IOpenApiMediaType media)
    {
#pragma warning disable CS0618 // Example is deprecated in 3.1 for Examples: both are declared examples.
        List<JsonNode?> own = [.. Given(media.Example), .. (media.Examples?.Values ?? []).Select(example => example.Value)];
        return own.Count > 0 ? own : [.. Given(media.Schema?.Example), .. media.Schema?.Examples ?? []];
#pragma warning restore CS0618
    }

    private static IEnumerable<JsonNode?> Given(JsonNode? example) => example is null ? [] : [example];

    private static bool Conform(List<JsonNode?> examples, IOpenApiSchema? schema, ContractSchemas schemas)
    {
        try
        {
            return schema is null || examples.TrueForAll(example => schemas.Of(schema).Violations(AsWritten(example)).Count == 0);
        }
        catch (Exception unevaluable) when (unevaluable is RefResolutionException or JsonSchemaException or ArgumentException or JsonException)
        {
            return false;
        }
    }

    /// <summary>The example with the nulls its author wrote: the parser replaces each by a text of its own.</summary>
    private static JsonNode? AsWritten(JsonNode? example) => example switch
    {
        null => null,
        _ when JsonNullSentinel.IsJsonNullSentinel(example) => null,
        JsonObject fields => new JsonObject(fields.Select(field => KeyValuePair.Create(field.Key, AsWritten(field.Value)))),
        JsonArray items => new JsonArray([.. items.Select(AsWritten)]),
        _ => example.DeepClone(),
    };
}
