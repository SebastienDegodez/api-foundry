using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Infrastructure.Checks;
using Json.Schema;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// The contents of the requests and of the responses of the operations of a contract, each with whether its schema accepts all
/// its examples. An example of a JSON content is judged as the bodies of a delivery are (<see cref="ContractSchema"/>), a
/// schema the validator cannot evaluate, or not within the <see cref="JudgementBudget"/> of the contract, proving none; an example of any other media type is taken as
/// given, no schema being able to judge it. The contents of one schema are judged together, and the schema is then
/// forgotten: a large contract never holds more than one.
/// </summary>
internal static class DeclaredExamples
{
    internal static IReadOnlyList<ContractContent> Of(OpenApiDocument api, IReadOnlyList<PathOperation> operations, CancellationToken cancellationToken)
    {
        var document = new Lazy<JsonObject>(() => ContractSchema.Document(api));
        var budget = new JudgementBudget();
        return
        [
            .. operations.SelectMany(found => Placed(found, MediaTypes.RequestBody, MediaTypes.Of(found.Operation.RequestBody))).GroupBy(Judge).SelectMany(contents => Judged(contents, document, "readOnly", budget, cancellationToken)),
            .. operations.SelectMany(found => MediaTypes.ResponsesOf(found.Operation).SelectMany(response => Placed(found, response.Key, MediaTypes.Of(response.Value)))).GroupBy(Judge).SelectMany(contents => Judged(contents, document, "writeOnly", budget, cancellationToken)),
        ];
    }

    /// <summary>The contents of a part of an operation, all at one place: a shared response may hold thousands of them.</summary>
    private static IEnumerable<PlacedContent> Placed(PathOperation found, string part, IEnumerable<KeyValuePair<string, IOpenApiMediaType>> contents)
    {
        var place = new ContractPlace(found.Name, part);
        return contents.Select(content => new PlacedContent(place, content.Key, content.Value));
    }

    /// <summary>What judges the examples of a content: the schema it declares, or the one it refers to; nothing for a content that is not JSON or declares none.</summary>
    private static object? Judge(PlacedContent content) =>
        new MediaType(content.Type).IsJson() ? (content.Media.Schema as OpenApiSchemaReference)?.Target ?? content.Media.Schema : null;

    private static IEnumerable<ContractContent> Judged(
        IGrouping<object?, PlacedContent> contents, Lazy<JsonObject> document, string withheld, JudgementBudget budget, CancellationToken cancellationToken)
    {
        ContractSchema? built = null;
        foreach (var (place, _, content) in contents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var examples = Examples(content);
            yield return new ContractContent(place, examples.Count > 0 && (contents.Key is null || Conform(examples, () => built ??= ContractSchema.Of(document.Value, content.Schema!, withheld), budget, cancellationToken)));
        }
    }

    /// <summary>The examples of a content: its own, else those of its schema; one without a value shows nothing.</summary>
    internal static List<JsonNode> Examples(IOpenApiMediaType media)
    {
#pragma warning disable CS0618 // Example is deprecated in 3.1 for Examples: both are declared examples.
        List<JsonNode?> own = [media.Example, .. (media.Examples?.Values ?? []).Select(example => example?.Value)];
        List<JsonNode?> shared = [media.Schema?.Example, .. media.Schema?.Examples ?? []];
#pragma warning restore CS0618
        return own.OfType<JsonNode>().ToList() is { Count: > 0 } given ? given : [.. shared.OfType<JsonNode>()];
    }

    /// <summary>Whether this schema accepts all these examples; one the validator cannot evaluate accepts none.</summary>
    internal static bool Conform(IReadOnlyList<JsonNode> examples, Func<ContractSchema> schema, JudgementBudget budget, CancellationToken cancellationToken)
    {
        try
        {
            return examples.All(example =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return budget.Accepts(schema(), AsWritten(example));
            });
        }
        catch (Exception unevaluable) when (unevaluable is RefResolutionException or JsonSchemaException or ArgumentException or JsonException)
        {
            return false;
        }
    }

    /// <summary>The example with the nulls its author wrote: the parser replaces each by a text of its own.</summary>
    internal static JsonNode? AsWritten(JsonNode? example) => example switch
    {
        null => null,
        _ when JsonNullSentinel.IsJsonNullSentinel(example) => null,
        JsonObject fields => new JsonObject(fields.Select(field => KeyValuePair.Create(field.Key, AsWritten(field.Value)))),
        JsonArray items => new JsonArray([.. items.Select(AsWritten)]),
        _ => example.DeepClone(),
    };

    /// <summary>A content of an operation, where it is, by its media type.</summary>
    private sealed record PlacedContent(ContractPlace Place, string Type, IOpenApiMediaType Media);
}
