namespace Foundry.Domain.ContractScores.Contract;

/// <summary>The type of a value (<c>string</c>) and its format (<c>date-time</c>), each none when the schema gives none.</summary>
public sealed record SchemaType(string? Name, string? Format)
{
    /// <summary>Whether its format says that it is a date (RFC 3339).</summary>
    internal bool IsADate() => IsAText() && Format is ("date" or "date-time");

    internal bool IsAText() => Name == "string";
}

/// <summary>The keywords of a schema: its type, and the names of all those it writes (<c>enum</c>, <c>maxLength</c>).</summary>
public sealed record SchemaKeywords(SchemaType Type, IReadOnlySet<string> Names)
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
    internal bool IsPrecise() => Keywords.HasOneOf(ValuesListed) || Keywords.Type.Name switch
    {
        "integer" or "number" or "boolean" => true,
        "string" => Keywords.HasOneOf("format", "pattern", "maxLength"),
        "array" => Items?.IsPrecise() is true,
        _ => Keywords.HasOneOf("properties", "patternProperties", "additionalProperties"),
    };

    /// <summary>Whether it is a text whose values the schema neither lists nor composes.</summary>
    internal bool IsAFreeText() => Keywords.Type.IsAText() && !Keywords.HasOneOf(ValuesListed);

    /// <summary>Whether it tells how its text is written.</summary>
    internal bool TellsItsForm() => Keywords.HasOneOf("format", "pattern");
}
