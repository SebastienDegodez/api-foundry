using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A path of a lifecycle (E3.5): its start, then the described transitions it follows, each leading to a state not
/// visited before.
/// </summary>
public sealed record LifecyclePath(LifecycleStart Start, ValueList<DescribedTransition> Transitions)
{
    internal static LifecyclePath From(LifecycleStart start) => new(start, []);

    /// <summary>The same path, one transition further.</summary>
    internal LifecyclePath Then(DescribedTransition next) => new(Start, Transitions.Append(next).ToValueList());

    /// <summary>The state it ends in.</summary>
    internal string End() => States()[^1];

    /// <summary>Its states in order: <c>PENDING</c>, <c>PAID</c>, <c>SHIPPED</c>.</summary>
    internal IReadOnlyList<string> States() =>
        Transitions.Select(next => next.Transition.To).Prepend(Start.State).ToList();

    /// <summary>Whether it already visits that state.</summary>
    internal bool Visits(string state) => States().Contains(state);

    /// <summary>Whether it follows at least one transition.</summary>
    internal bool Moves() => Transitions.Count > 0;

    /// <summary>
    /// The steps of its workflow, as matched steps (E3.4): the start's operation, then each transition's, each capturing
    /// the state it leads to in the field.
    /// </summary>
    internal IReadOnlyList<MatchedStep> Steps(StateField field) =>
        Transitions.Select(next => Step(field, next.Operation, next.Transition.To))
            .Prepend(Step(field, Start.Operation, Start.State)).ToList();

    /// <summary>The text of each step: its state, then each transition.</summary>
    internal IReadOnlyList<string> Texts() =>
        Transitions.Select(next => next.Transition.Text()).Prepend(Start.State).ToList();

    private static MatchedStep Step(StateField field, WorkflowOperation operation, string state) =>
        new(operation.Key, new[] { KeyValuePair.Create(field.Name, state) });
}
