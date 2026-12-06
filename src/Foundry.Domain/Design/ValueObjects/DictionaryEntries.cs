using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What a team dictionary holds (E1.1): the field it targets and its values as text, in file order.</summary>
public sealed record DictionaryEntries
{
    public DictionaryEntries(string field, IEnumerable<string> values)
    {
        Field = field;
        Values = [.. values];
    }

    public string Field { get; }

    public ValueList<string> Values { get; }

    internal bool Targets(ValueField valueField) => ValueField.Normalized(Field) == valueField.NormalizedName();

    internal bool TargetsName(string name) => ValueField.Normalized(Field) == ValueField.Normalized(name);

    internal bool TargetsAnyOf(ISet<string> normalizedFieldNames) => normalizedFieldNames.Contains(ValueField.Normalized(Field));

    /// <summary>
    /// One of its values that is a value of the field's type, as JSON, drawn with these draws; none when no value has
    /// the field's type.
    /// </summary>
    internal ExampleValue? ValueFor(ValueField valueField, IDraws draws)
    {
        var fitting = Fitting(valueField);
        return fitting.Count == 0 ? null : new ExampleValue(draws.OneOf(fitting));
    }

    /// <summary>
    /// Every value that is a value of the field's type, as JSON, each drawn in turn among those not drawn yet with
    /// these draws. The draws are made once, when called: the list can be read again.
    /// </summary>
    internal IReadOnlyList<ExampleValue> ValuesFor(ValueField valueField, IDraws draws)
    {
        var remaining = Fitting(valueField).ToList();
        return Enumerable.Range(0, remaining.Count).Select(_ => Drawn(remaining, draws)).Select(json => new ExampleValue(json)).ToList();
    }

    private static string Drawn(List<string> remaining, IDraws draws)
    {
        var index = draws.Below(remaining.Count);
        var drawn = remaining[index];
        remaining.RemoveAt(index);
        return drawn;
    }

    private List<string> Fitting(ValueField valueField)
    {
        var type = valueField.Schema.Type;
        return [.. Values.Select(type.Literal).OfType<string>()];
    }
}
