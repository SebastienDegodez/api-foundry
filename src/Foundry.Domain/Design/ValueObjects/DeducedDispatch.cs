using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The dispatch rule deduced for an operation and its examples (#626): whether Microcks needs it written, the dispatcher it
/// writes (declarative for a single criterion, JS otherwise, AC-03), the examples its own request does not reach (AC-05)
/// and the rule in plain words (AC-06).
/// </summary>
public sealed class DeducedDispatch(OperationExamples examples, DispatchRule rule)
{
    public OperationKey Operation() => examples.Operation.Operation;

    /// <summary>
    /// Whether the rule must be written: Microcks infers a dispatcher on path and query parameters alone (URI_PARTS,
    /// URI_PARAMS, URI_ELEMENTS), and it reaches every example when the rule routes on nothing else and falls back on the
    /// nominal example.
    /// </summary>
    public bool Needed() =>
        rule.Otherwise.Value != examples.Nominal()?.Name() || rule.Choices.Any(choice => !InferredByMicrocks(choice.Condition));

    /// <summary>The dispatcher of Microcks the rule is written as.</summary>
    public MicrocksDispatcher Dispatcher() => DeclarativeEmitter.Emit(rule) ?? JsEmitter.Emit(rule);

    /// <summary>Each example the rule does not serve for its own request, with the example served instead.</summary>
    public IEnumerable<UnreachableExample> Unreachable() =>
        Replayed(examples.Examples).Where(unreachable => unreachable.Example != unreachable.Reached);

    /// <summary>Each negative left out of the mock, with the example served instead (#965).</summary>
    internal IEnumerable<UnreachableExample> LeftOut() => Replayed(examples.LeftOut);

    /// <summary>The example the rule serves to a request, as the mock would.</summary>
    public ExampleName Reached(IDispatchValueVisitor<string?> request) => DispatchEvaluator.Reached(rule, request);

    /// <summary>The rule in plain words, one line per choice, the fallback last.</summary>
    public IReadOnlyList<string> Description() => DispatchDescriber.Describe(rule);

    private IEnumerable<UnreachableExample> Replayed(ValueList<Example> replayed) =>
        replayed.Select(example => new UnreachableExample(new ExampleName(example.Name()), Reached(examples.Replay(example))));

    private static bool InferredByMicrocks(IDispatchCondition condition) =>
        condition is OneOfCondition { Value: PathValue or QueryValue }
        || (condition is AllCondition all && all.Conditions.All(InferredByMicrocks));
}

/// <summary>An example its own request does not reach: the rule serves <paramref name="Reached"/> instead.</summary>
public sealed record UnreachableExample(ExampleName Example, ExampleName Reached);
