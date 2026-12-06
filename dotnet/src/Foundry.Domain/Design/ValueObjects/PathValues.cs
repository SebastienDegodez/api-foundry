namespace Foundry.Domain.Design;

/// <summary>
/// The values a concrete path gives the parameters of an operation's path template: <c>name = Millefeuille</c> for
/// <c>/pastry/Millefeuille</c> and <c>/pastry/{name}</c>.
/// </summary>
public sealed class PathValues
{
    private readonly OrderedDictionary<string, string> values;

    public PathValues(IReadOnlyDictionary<string, string> values)
    {
        this.values = OrderedMaps.Copy(values);
    }

    /// <summary>The value the path gives that parameter, if it is one of the template's.</summary>
    internal string? Value(string name) => values.GetValueOrDefault(name);

    /// <summary>The names of the template's parameters, in path order.</summary>
    internal IReadOnlyList<string> Names() => [.. values.Keys];

    internal int Count() => values.Count;

    /// <summary>
    /// These values as example parameters, each a JSON string, followed by the other parameters a path parameter does
    /// not already name.
    /// </summary>
    internal OrderedDictionary<string, ExampleValue> WithParameters(IReadOnlyDictionary<string, ExampleValue> others)
    {
        var parameters = new OrderedDictionary<string, ExampleValue>();
        foreach (var (name, value) in values)
        {
            parameters[name] = ExampleValue.OfText(value);
        }

        foreach (var (name, value) in others)
        {
            parameters.TryAdd(name, value);
        }

        return parameters;
    }
}
