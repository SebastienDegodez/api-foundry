namespace Foundry.Domain.Catalogue;

/// <summary>The opening of the fields of a GraphQL type in place, down to a number of levels.</summary>
internal sealed record GraphQlOpening(GraphQlTypes Types, int Levels)
{
    /// <summary>Each of these fields, followed by those of its type when it is opened; read one by one, so that who asks for a few never waits for all.</summary>
    internal IEnumerable<GraphQlRow> Rows(IEnumerable<GraphQlField> fields, GraphQlTrail trail) =>
        fields.SelectMany(field => Under(field, trail).Prepend(new GraphQlRow(trail, field)));

    /// <summary>The type of this field when its own fields are read in place; none when its name stands for them.</summary>
    internal GraphQlType? Opened(GraphQlField field, GraphQlTrail trail) =>
        Types.Of(field) is { } type && type.IsReadInPlace() && Reaches(type, trail) ? type : null;

    /// <summary>Whether a type is still within the levels, and was not crossed before.</summary>
    internal bool Reaches(GraphQlType type, GraphQlTrail trail) => trail.Depth() + 1 < Levels && !trail.HasCrossed(type);

    private IEnumerable<GraphQlRow> Under(GraphQlField field, GraphQlTrail trail) =>
        Opened(field, trail) is { } type ? Rows(type.Fields(), trail.Into(field, type)) : [];
}
