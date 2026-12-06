using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Chooses the named example a step takes (E3.2, E3.4): the first, in contract order, whose success body holds each
/// criterion's value and whose parameters hold the values the earlier steps' examples produce where the links read
/// them. A name Foundry may not write (over <see cref="NamedValue.Longest"/> characters, shaped like a secret or reading
/// as a value) is never chosen.
/// </summary>
internal static class ExampleChoice
{
    private const string Body = "$response.body#";

    internal static IReadOnlyList<NamedExample> Nameable(IEnumerable<NamedExample> examples) =>
        examples.Where(example => SafeName.Writable(example.Name)).ToList();

    internal static NamedExample? Coherent(
        IEnumerable<NamedExample> candidates,
        IReadOnlyList<FieldCriterion> criteria,
        IReadOnlyList<ChainedInput> inputs,
        Func<StepId, NamedExample?> producers) =>
        candidates.Where(example => Holds(example, criteria))
            .FirstOrDefault(example => inputs.All(input => Agrees(example, input, producers)));

    private static bool Holds(NamedExample example, IReadOnlyList<FieldCriterion> criteria) =>
        criteria.All(criterion => criterion.Value == example.Scalars.Body.GetValueOrDefault(criterion.Pointer()));

    private static bool Agrees(NamedExample example, ChainedInput input, Func<StepId, NamedExample?> producers)
    {
        var expression = input.Output.Expression();
        var produced = expression.StartsWith(Body, StringComparison.Ordinal) && producers(input.Output.Producer()) is { } producer
            ? producer.Scalars.Body.GetValueOrDefault(expression[Body.Length..])
            : null;
        return produced is null || produced == example.Scalars.Parameters.GetValueOrDefault(input.Parameter.Name);
    }
}
