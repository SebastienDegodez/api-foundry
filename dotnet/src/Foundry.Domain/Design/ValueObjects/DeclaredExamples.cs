namespace Foundry.Domain.Design;

/// <summary>The examples a contract declares for a body, by name, in contract order.</summary>
public sealed class DeclaredExamples
{
    private readonly OrderedDictionary<string, ExampleValue> examples;

    public DeclaredExamples(OrderedDictionary<string, ExampleValue> examples)
    {
        this.examples = new OrderedDictionary<string, ExampleValue>(examples);
    }

    public static DeclaredExamples None() => new(new OrderedDictionary<string, ExampleValue>());

    internal ExampleValue? First() => examples.Values.FirstOrDefault();
}
