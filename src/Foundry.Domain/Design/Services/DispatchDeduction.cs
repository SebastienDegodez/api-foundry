using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Deduces the dispatch rule of an operation from what the generation varied between its examples (#626 AC-02), in a stable
/// order: first, the example answering a request without the credential the secured operation requires; then each negative
/// that leaves out a required header, routed by that header alone, whatever its path values (#965); then each other
/// example, routed by what its request changes from the nominal one; last, the 404 an unknown path parameter gets, as the
/// fallback, the nominal example routed by its own path values before it; without such a 404, the nominal example is the
/// fallback. An example whose request changes nothing from the nominal one gets no choice: the evaluator finds it unreached.
/// </summary>
public static class DispatchDeduction
{
    private const string NotFound = "404";

    /// <summary>The deduced dispatch; none for an operation with fewer than two examples or no nominal one.</summary>
    public static DeducedDispatch? Of(OperationExamples examples) =>
        examples.Nominal() is { } nominal && examples.Examples.Count > 1 ? new DeducedDispatch(examples, Rule(examples, nominal)) : null;

    private static DispatchRule Rule(OperationExamples examples, Example nominal)
    {
        var paths = examples.Operation.PathParameters();
        var security = examples.Security();
        var fallback = examples.Examples.FirstOrDefault(example =>
            example != nominal && example != security && example.Response().Status == NotFound && OnPathOnly(nominal, example, paths));
        var routed = examples.Examples.Where(example => example != nominal && example != security && example != fallback)
            .Select(example => Choice(Routed(examples.Operation, example, RequestDifferences.Between(nominal.Request(), example.Request(), paths)), example));
        var nominalChoice = fallback is null ? null : Choice(RequestDifferences.Between(fallback.Request(), nominal.Request(), paths), nominal);
        var choices = routed.OfType<DispatchChoice>().ToLookup(choice => choice.Condition is MissingCondition { Value: HeaderValue });
        IEnumerable<DispatchChoice?> ordered = [Credential(examples, security), .. choices[true], .. choices[false], nominalChoice];
        return new DispatchRule([.. ordered.OfType<DispatchChoice>()], new ExampleName((fallback ?? nominal).Name()));
    }

    private static DispatchChoice? Credential(OperationExamples examples, Example? security) =>
        security is null ? null : new DispatchChoice(new MissingCondition(new HeaderValue(examples.Operation.Credential()!.Header)), new ExampleName(security.Name()));

    private static bool OnPathOnly(Example nominal, Example example, IReadOnlySet<string> paths) =>
        RequestDifferences.Between(nominal.Request(), example.Request(), paths) is { Count: > 0 } differences
        && differences.All(difference => difference is OneOfCondition { Value: PathValue });

    /// <summary>
    /// What routes an example: its differences, but for a negative, which no value of a declared header makes invalid (a nominal
    /// delivered before the headers were sent lacks them), and which the header alone routes when it leaves one out, its path
    /// values being its own only to tell its request apart (#965).
    /// </summary>
    private static ValueList<IDispatchCondition>? Routed(ContractOperation operation, Example example, ValueList<IDispatchCondition>? differences)
    {
        if (differences is null || example.Technique().Text != Technique.ConstraintNegative.Text)
        {
            return differences;
        }

        var own = differences.Where(difference => difference is not OneOfCondition { Value: HeaderValue header } || !operation.DeclaresHeader(header.Name)).ToList();
        return own.Where(difference => difference is not OneOfCondition { Value: PathValue }).ToList() is [MissingCondition { Value: HeaderValue } leftOut] ? [leftOut] : [.. own];
    }

    private static DispatchChoice? Choice(ValueList<IDispatchCondition>? differences, Example example) =>
        differences is { Count: > 0 } ? new DispatchChoice(Condition(differences), new ExampleName(example.Name())) : null;

    private static IDispatchCondition Condition(ValueList<IDispatchCondition> differences) =>
        differences.Count == 1 ? differences[0] : new AllCondition(differences);
}
