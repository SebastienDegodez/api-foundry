using Foundry.Domain.SharedKernel;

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

    /// <summary>
    /// The examples of an operation as the mock will hold them. A header its contract declares and that an example in place
    /// does not send, delivered before the generation sent it, is not taken into account in its dispatch: the rule stays the
    /// one of the examples without it, and the negative that leaves it out is left out itself (#965).
    /// </summary>
    internal OperationExamples InTheMock(ContractOperation operation, IReadOnlyList<Example> generated)
    {
        var unsent = generated.SelectMany(example => Unsent(operation, example)).ToHashSet();
        var omitting = generated.ToLookup(example => example.Omits(unsent));
        return new OperationExamples(operation, new MockedExamples([.. omitting[false].Select(example => InTheMock(example).Without(unsent))], [.. omitting[true]]));
    }

    private IEnumerable<string> Unsent(ContractOperation operation, Example generated)
    {
        var sent = InTheMock(generated).Request().Parameters;
        return generated.Request().Parameters.HeaderNames().Where(header => operation.DeclaresHeader(header) && sent.Header(header) is null);
    }

    /// <summary>The example as the mock will hold it: the one already delivered under its name, else the one generated.</summary>
    private Example InTheMock(Example generated) =>
        InPlace.FirstOrDefault(example => example.Key.Name == generated.Key().Name && generated.Operation().IsReadAs(example.Key.Operation))?.InPlaceOf(generated) ?? generated;
}
