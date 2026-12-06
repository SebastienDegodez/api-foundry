namespace Foundry.Domain.Design;

/// <summary>The path and query values of an observed call by name, each a JSON string, as its candidate keeps them.</summary>
internal sealed class ObservedParameters
{
    private readonly OrderedDictionary<string, ExampleValue> values;

    internal ObservedParameters(IReadOnlyDictionary<string, ExampleValue> values)
    {
        this.values = OrderedMaps.Copy(values);
    }

    /// <summary>The value of that parameter; null when the call has none.</summary>
    internal ExampleValue? Named(string name) => values.TryGetValue(name, out var value) ? value : null;
}
