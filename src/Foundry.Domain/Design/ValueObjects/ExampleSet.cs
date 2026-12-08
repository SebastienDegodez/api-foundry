namespace Foundry.Domain.Design;

/// <summary>The examples designed for one contract, in design order (E1.2): no example key twice.</summary>
public sealed class ExampleSet
{
    private readonly IReadOnlyList<Example> examples;

    public ExampleSet(IReadOnlyList<Example> examples)
    {
        var keys = new HashSet<ExampleKey>();
        if (examples.Select(example => example.Key()).FirstOrDefault(key => !keys.Add(key)) is { } duplicate)
        {
            // Stryker disable once String : exception message, read by no behaviour
            throw new ArgumentException("Two examples are named " + duplicate);
        }

        this.examples = [.. examples];
    }

    public IEnumerable<Example> Stream() => examples;

    /// <summary>The examples whose every value the contract accepts (E1.3).</summary>
    public ExampleSet Valid() => Keeping(example => example.IsValid());

    /// <summary>The examples one of whose values comes from the AI (E4.4).</summary>
    public ExampleSet SuggestedByAi() => Keeping(example => example.IsSuggestedByAi());

    /// <summary>The examples none of whose values comes from the AI.</summary>
    public ExampleSet WithoutAi() => Keeping(example => !example.IsSuggestedByAi());

    public bool IsEmpty() => examples.Count == 0;

    internal ExampleSet Keeping(Func<Example, bool> kept) => new(examples.Where(kept).ToList());

    internal ExampleSet Plus(ExampleSet other) => new(examples.Concat(other.examples).ToList());
}
