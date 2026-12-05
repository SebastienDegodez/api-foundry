namespace Foundry.Domain.Design;

/// <summary>The parameters of an example request by name, in contract order.</summary>
public sealed class ExampleParameters
{
    private readonly OrderedDictionary<string, ExampleValue> parameters;

    public ExampleParameters(OrderedDictionary<string, ExampleValue> parameters)
    {
        this.parameters = new OrderedDictionary<string, ExampleValue>(parameters);
    }

    public bool IsEmpty() => parameters.Count == 0;

    public void ForEach(Action<string, ExampleValue> parameter)
    {
        foreach (var entry in parameters)
        {
            parameter(entry.Key, entry.Value);
        }
    }
}
