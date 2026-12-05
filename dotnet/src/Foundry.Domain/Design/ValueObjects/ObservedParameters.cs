namespace Foundry.Domain.Design;

/// <summary>The path and query values of an observed call by name, each a JSON string, as its candidate keeps them.</summary>
internal sealed class ObservedParameters
{
    private readonly OrderedDictionary<string, ExampleValue> values;

    internal ObservedParameters(OrderedDictionary<string, ExampleValue> values)
    {
        this.values = new OrderedDictionary<string, ExampleValue>(values);
    }

    internal ExampleValue? Named(string name) => values.TryGetValue(name, out var value) ? value : null;
}
