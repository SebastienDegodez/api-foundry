namespace Foundry.Domain.Design;

/// <summary>
/// Rank 2 of PRD §9, the Gherkin: the value one row of a scenario's <c>Examples</c> tables, or a step pattern's
/// parameter, gives the scalar field of the same normalized name, with the origin <c>gherkin &lt;scenario reference&gt;</c>;
/// the first cell in order when two names normalize alike. Built for one example; an object or an array is composed from
/// its members, never taken from a cell.
/// </summary>
internal sealed class GherkinValues : IValueSource
{
    private readonly ValueOrigin origin;
    private readonly OrderedDictionary<string, string> values;

    internal GherkinValues(ScenarioReference scenario, OrderedDictionary<string, string> values)
    {
        origin = ValueOrigin.Gherkin(scenario);
        this.values = new OrderedDictionary<string, string>(values);
    }

    public ValueRank Rank() => ValueRank.Gherkin;

    public ResolvedValue? ValueOf(ValueField field)
    {
        SchemaType type = field.Schema().Type();
        if (type.IsObject() || type.IsArray())
        {
            return null;
        }

        return ScenarioCell.Named(values, field.Name()) is { } text
            ? new ResolvedValue(ScenarioCell.Json(field.Schema(), text), origin)
            : null;
    }
}
