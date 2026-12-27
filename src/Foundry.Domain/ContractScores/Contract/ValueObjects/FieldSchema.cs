namespace Foundry.Domain.ContractScores.Contract;

/// <summary>The keywords of a schema: its type (<c>string</c>), none when it gives none, and the names of the others it writes (<c>enum</c>, <c>maxLength</c>).</summary>
public sealed record SchemaKeywords(string? Type, IReadOnlySet<string> Names)
{
    /// <summary>Whether it writes one of these keywords.</summary>
    internal bool HasOneOf(params IEnumerable<string> keywords) => Names.Overlaps(keywords);
}

/// <summary>
/// The schema of a field, as far as its permitted values go: its keywords and, for a list, the schema of its items, none when
/// it gives none.
/// </summary>
public sealed record FieldSchema(SchemaKeywords Keywords, FieldSchema? Items)
{
    private static readonly string[] ValuesListed = ["enum", "const", "allOf", "anyOf", "oneOf"];

    /// <summary>
    /// Whether it tells the permitted values: it lists or composes them; else a number or a boolean does by its type, a text
    /// by its format, its pattern or its longest length, an object by its fields and a list by its items.
    /// </summary>
    internal bool IsPrecise() => Keywords.HasOneOf(ValuesListed) || Keywords.Type switch
    {
        "integer" or "number" or "boolean" => true,
        "string" => Keywords.HasOneOf("format", "pattern", "maxLength"),
        "array" => Items?.IsPrecise() is true,
        _ => Keywords.HasOneOf("properties", "patternProperties", "additionalProperties"),
    };
}
