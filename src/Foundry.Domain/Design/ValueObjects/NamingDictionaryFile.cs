namespace Foundry.Domain.Design;

/// <summary>
/// A team dictionary as <c>path.naming v2</c> reads it: its name (<c>customers.csv</c>) and its field and values (E1.1,
/// E2.8).
/// </summary>
public sealed record NamingDictionaryFile(string Name, DictionaryEntries Entries)
{
    /// <summary>
    /// The parameter named after its field, when one of the values a place of the path took is one of its values, and
    /// its field is a valid, telling name.
    /// </summary>
    internal NamedSegment? NameOf(IReadOnlyList<PathSegment> values)
    {
        ParameterName? field = ParameterName.Valid(Entries.Field) ? new ParameterName(Entries.Field) : null;
        return field is not null && !field.Generic() && HoldsAnyOf(values) ? new NamedSegment(field, NamingOrigin.Dictionary(Name)) : null;
    }

    private bool HoldsAnyOf(IReadOnlyList<PathSegment> values) => values.Select(value => value.Decoded()).Any(Entries.Values.Contains);
}
