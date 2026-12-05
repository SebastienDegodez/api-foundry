namespace Foundry.Domain.Design;

/// <summary>The examples a contract declares for a body, by name, in contract order.</summary>
public sealed class DeclaredExamples
{
    private readonly OrderedDictionary<string, ExampleValue> examples;

    public DeclaredExamples(IReadOnlyDictionary<string, ExampleValue> examples)
    {
        this.examples = OrderedMaps.Copy(examples);
    }

    public static DeclaredExamples None() => new(new Dictionary<string, ExampleValue>());

    /// <summary>The first example in contract order; null when there is none.</summary>
    internal ExampleValue? First() => examples.Values.FirstOrDefault();
}
