namespace Foundry.Domain.Design;

/// <summary>
/// The value a first design drew for the identifier its operation's path ends with (<c>orderId</c> of <c>GET
/// /orders/{orderId}</c>), given again, with its own origin (a dispatch key, a generator, the contract), to that parameter
/// and to the <c>id</c> of the response body when its schema accepts it (E3.8): the resource answered is the one the
/// request names, and nobody traces the drawn value to the workflow.
/// </summary>
internal sealed record DrawnIdentifier(string Parameter, ResolvedValue Drawn) : IValueSource
{
    public ValueRank Rank => ValueRank.Technique;

    public ResolvedValue? ValueOf(ValueField field)
    {
        if (field.Path.Equals(ValuePath.Parameter(Parameter)))
        {
            return Drawn;
        }

        var asked = field.Path.Equals(ValuePath.ResponseBody().Property("id")) && !field.Schema.Type.IsObject() && !field.Schema.Type.IsArray();
        return asked ? Written(field.Schema) : null;
    }

    /// <summary>
    /// The drawn value written against the <c>id</c>'s schema, origin kept; none when that schema refuses it (<c>ORD-0</c>
    /// for an integer), so that the <c>id</c> is left to the other sources.
    /// </summary>
    internal ResolvedValue? Written(SchemaSpecification schema)
    {
        var text = Drawn.Value.Text();
        return ScenarioCell.Accepted(schema, text) ? new ResolvedValue(ScenarioCell.Json(schema, text), Drawn.Origin) : null;
    }
}
