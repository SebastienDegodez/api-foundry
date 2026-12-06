using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// <c>state.transitions v1</c> (PRD §8, E3.5): the lifecycles of a contract. Each state field (<see cref="StateField"/>)
/// of the success bodies is one lifecycle, at most <see cref="MostLifecycles"/> (the others counted <c>lifecycle</c>),
/// read on at most <see cref="MostOperations"/> operations that hold it: its starts, an operation other than <c>GET</c>
/// without path parameter answering a state, and the transitions its examples describe along the links of the
/// <see cref="LinkedContract"/> (<see cref="TransitionFinder"/>; a lifecycle whose examples were not all compared counted
/// <c>pair</c>). Pure and deterministic.
/// </summary>
/// <remarks>A static class: the Java instance method reads no instance data (CA1822), so <c>new StateTransitionsV1().lifecycles(c)</c> is <c>StateTransitionsV1.Lifecycles(c)</c>.</remarks>
public static class StateTransitionsV1
{
    internal const int MostLifecycles = 5;
    internal const int MostOperations = 50;
    private const string Lifecycle = "lifecycle";
    private const string Pair = "pair";
    private const string Read = "GET ";

    /// <summary>The reference of the algorithm: <c>state.transitions</c> version 1.</summary>
    public static AlgorithmReference Algorithm => new("state.transitions", 1);

    public static Lifecycles Lifecycles(LinkedContract contract)
    {
        var fields = contract.Operations().Operations
            .SelectMany(operation => operation.Fields()).Where(field => StateField.Names(field.Name))
            .Distinct().Select(field => new StateField(field)).ToList();
        var finders = fields.Take(MostLifecycles).Select(field => new TransitionFinder(field)).ToList();
        var lifecycles = finders.Select(finder => LifecycleOf(contract, finder)).ToValueList();
        return new Lifecycles(lifecycles,
            new WorkflowOmissions(new[]
            {
                new WorkflowOmission(Lifecycle, fields.Count - finders.Count),
                new WorkflowOmission(Pair, finders.Count(finder => finder.Bounded())),
            }));
    }

    private static Lifecycle LifecycleOf(LinkedContract contract, TransitionFinder finder)
    {
        var field = finder.Field();
        var operations = contract.Operations().Operations.Where(field.HeldBy).Take(MostOperations).ToList();
        return new Lifecycle(field, new LifecycleGraph(
            new LifecycleStarts(operations.Where(Creates).SelectMany(operation => Starts(field, operation)).ToList()),
            new DescribedTransitions(operations.SelectMany(producer => finder.From(producer, operations, contract)).ToList())));
    }

    private static IEnumerable<LifecycleStart> Starts(StateField field, WorkflowOperation operation) =>
        operation.Examples().Select(field.StateOf).OfType<string>().Select(state => new LifecycleStart(state, operation));

    /// <summary>Whether it creates a resource: not a <c>GET</c>, no path parameter.</summary>
    private static bool Creates(WorkflowOperation operation) =>
        !operation.Key.Value.StartsWith(Read, StringComparison.Ordinal)
        && operation.Parameters().All(parameter => parameter.Place != ParameterPlace.Path);
}
