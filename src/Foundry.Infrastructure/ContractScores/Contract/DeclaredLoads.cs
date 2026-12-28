using System.Globalization;
using System.Text.Json.Nodes;
using Foundry.Domain.ContractScores.Contract;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// What the bodies of a contract make an agent write and read: the fields of a request, and the weight of a row of an answer, read in
/// its example, else measured on its schema (<see cref="SchemaSizes"/>). Whether that is too much is not told here.
/// </summary>
internal sealed class DeclaredLoads
{
    /// <summary>The characters of a token, as the providers of models count on average.</summary>
    private const int CharactersPerToken = 4;

    private readonly SchemaSizes sent = new(schema => schema.ReadOnly);
    private readonly SchemaSizes received = new(schema => schema.WriteOnly);

    /// <summary>What a request body asks for at most, whatever its media type; none without a body.</summary>
    internal SentBody? Sent(IOpenApiRequestBody? body)
    {
        if (body is null)
        {
            return null;
        }

        var size = MediaTypes.Of(body).Where(content => !DeclaredFields.SaysNothing(content.Value.Schema)).Select(content => sent.Of(content.Value.Schema))
            .Aggregate(SchemaSize.Nothing, (largest, other) => largest.OrLarger(other));
        return new SentBody(size.Fields, size.Levels);
    }

    /// <summary>The rows a content lists: those of the list it is, else of the only list of objects it holds; none otherwise.</summary>
    internal ListedRows? Rows(IOpenApiMediaType content) => content.Schema switch
    {
        null => null,
        { Type: { } type } list when type.HasFlag(JsonSchemaType.Array) => new ListedRows(TokensOf(DeclaredExamples.Examples(content), list), new RowsHolder(false, list.MaxItems)),
        var holder when Held(holder) is { } held => new ListedRows(
            TokensOf(DeclaredExamples.Examples(content).Select(example => (example as JsonObject)?[held.Key]), held.Value),
            new RowsHolder(true, held.Value.MaxItems)),
        _ => null,
    };

    /// <summary>The largest number a parameter takes, the smallest when its parts each tell one; none when the contract writes none.</summary>
    internal static int? Maximum(IOpenApiParameter parameter) => (parameter.Schema ?? parameter.Content?.Values.FirstOrDefault()?.Schema) is { } schema
        ? SchemaParts.Of(schema).Select(Maximum).Min()
        : null;

    private static int? Maximum(IOpenApiSchema schema) => schema.Enum is { Count: > 0 } values
        ? values.Select(value => Whole(Number(value?.ToString()))).Max()
        : Whole(Number(schema.Maximum)) ?? Whole(Math.Ceiling(Number(schema.ExclusiveMaximum) ?? double.NaN) - 1);

    private static double? Number(string? written) => double.TryParse(written, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static int? Whole(double? number) => number is { } given && !double.IsNaN(given) ? (int)Math.Clamp(given, 0, int.MaxValue) : null;

    /// <summary>The only list of objects among the fields of an object, those it takes from the schemas it is made of included.</summary>
    private static KeyValuePair<string, IOpenApiSchema>? Held(IOpenApiSchema holder)
    {
        var lists = SchemaParts.Of(holder)
            .SelectMany(part => part.Properties ?? new Dictionary<string, IOpenApiSchema>())
            .Where(property => property.Value?.Items is { } items && IsAnObject(items))
            .DistinctBy(property => property.Key).Take(2).ToList();
        return lists is [var only] ? only : null;
    }

    private static bool IsAnObject(IOpenApiSchema items) => items.Properties?.Count > 0 || items.AllOf?.Count > 0 || items.OneOf?.Count > 0 || items.AnyOf?.Count > 0;

    /// <summary>The tokens of a row: the average one of the heaviest example that shows some, that of the list itself included, else what the schema of the rows measures.</summary>
    private int TokensOf(IEnumerable<JsonNode?> examples, IOpenApiSchema list)
    {
#pragma warning disable CS0618 // Example is deprecated in 3.1 for Examples: both are declared examples.
        IEnumerable<JsonNode?> own = [list.Example, .. list.Examples ?? []];
#pragma warning restore CS0618
        var shown = examples.Concat(own).OfType<JsonArray>().Where(rows => rows.Count > 0)
            .Select(rows => (received.Written(rows) - 2) / rows.Count) // The brackets aside, the commas counted: an agent reads them too.
            .DefaultIfEmpty(0).Max();
        var characters = shown > 0 ? shown : received.Of(list.Items).Characters;
        return (int)Math.Max((characters + CharactersPerToken - 1) / CharactersPerToken, 1);
    }
}
