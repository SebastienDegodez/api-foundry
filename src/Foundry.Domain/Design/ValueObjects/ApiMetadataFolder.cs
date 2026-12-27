namespace Foundry.Domain.Design;

/// <summary>
/// What the folder of an API already holds: the dispatchers its APIMetadata files fix, so that the generation never
/// replaces one (#626 AC-07), and, for a run whose examples are merged into it, the examples its APIExamples files deliver,
/// which the merge leaves as they are.
/// </summary>
public sealed class ApiMetadataFolder(IReadOnlyList<FixedDispatcher> fixedDispatchers)
{
    /// <summary>The examples the merge leaves as they are, in the order of the files; none for a run that merges nothing.</summary>
    public IReadOnlyList<ExampleInPlace> InPlace { get; init; } = [];

    public IReadOnlyList<FixedDispatcher> FixedDispatchers() => fixedDispatchers;

    /// <summary>The example as the mock will hold it: the one already delivered under its name, else the one generated.</summary>
    internal Example InTheMock(Example generated) =>
        InPlace.FirstOrDefault(example => example.Key == generated.Key())?.InPlaceOf(generated) ?? generated;
}
