namespace Foundry.Domain.Design;

/// <summary>
/// One scalar field of an operation's request: a parameter, or a property of an object body; its position in the
/// request and its schema.
/// </summary>
public sealed record RequestField(FieldPosition Position, SchemaSpecification Schema)
{
    public RequestField(FieldLocation location, FieldPath path, SchemaSpecification schema)
        : this(new FieldPosition(location, path), schema)
    {
    }

    public FieldPath Path => Position.Path;

    internal bool IsInBody() => Position.IsInBody();

    /// <summary>Where the field sits in an example's request.</summary>
    internal ValuePath ValuePath() => Position.ValuePath();

    /// <summary>
    /// Whether the scenario value naming the field, by its own name, is one its schema rejects (E1.3); no value names
    /// it, none is rejected.
    /// </summary>
    internal bool Rejects(IReadOnlyDictionary<string, string> cells) =>
        ScenarioCell.Named(cells, Path.Last()) is { } text && !ScenarioCell.Accepted(Schema, text);
}
