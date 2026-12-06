namespace Foundry.Domain.Design;

/// <summary>
/// Finds the transitions the named examples of one lifecycle describe (E3.5): an operation whose success body holds the
/// state field links to an operation other than <c>GET</c> that holds it too; an example of the target describes the
/// transition from the state an example of the producer answers to the state it answers itself when, for every parameter
/// of the link written <c>$response.body#&lt;pointer&gt;</c>, it takes the value the producer's example answers there,
/// and the states differ. A link without such a parameter describes nothing. At most <see cref="MostPairs"/> pairs of
/// examples compared.
/// </summary>
internal sealed class TransitionFinder
{
    internal const int MostPairs = 10_000;

    private const string Body = "$response.body#";
    private const string Read = "GET ";

    private readonly StateField stateField;
    private readonly SearchBudget budget = new(MostPairs);

    internal TransitionFinder(StateField field)
    {
        stateField = field;
    }

    /// <summary>The transitions described from that producer to these operations.</summary>
    internal IEnumerable<DescribedTransition> From(WorkflowOperation producer, IReadOnlyList<WorkflowOperation> operations, LinkedContract contract) =>
        contract.Links(producer).TakeWhile(_ => !budget.Exhausted()).Select(traced => traced.Link)
            .SelectMany(link => operations.TakeWhile(_ => !budget.Exhausted()).Where(Changes)
                .Where(target => target.TargetedBy(link)).SelectMany(target => Pairs(link, producer, target)));

    internal StateField Field() => stateField;

    /// <summary>Whether a bound stopped the comparison of examples.</summary>
    internal bool Bounded() => budget.Exhausted();

    private IEnumerable<DescribedTransition> Pairs(ContractLink link, WorkflowOperation producer, WorkflowOperation target) =>
        producer.Examples().TakeWhile(_ => !budget.Exhausted())
            .SelectMany(before => target.Examples().TakeWhile(_ => budget.Spend())
                .Select(after => Transition(link, before, after)).OfType<StateTransition>())
            .Select(transition => new DescribedTransition(transition, target));

    private StateTransition? Transition(ContractLink link, NamedExample before, NamedExample after) =>
        stateField.StateOf(before) is { } leaving
        && stateField.StateOf(after) is { } reaching
        && reaching != leaving
        && Agree(link, before, after)
            ? new StateTransition(leaving, reaching)
            : null;

    /// <summary>
    /// Whether the target's example takes, at each parameter the link reads in the body, the value the producer's example
    /// answers there; at least one.
    /// </summary>
    private static bool Agree(ContractLink link, NamedExample before, NamedExample after)
    {
        var read = link.Parameters.Where(parameter => parameter.Expression.StartsWith(Body, StringComparison.Ordinal)).ToList();
        return read.Count > 0
            && read.All(parameter => before.Scalars.Body.GetValueOrDefault(parameter.Expression[Body.Length..]) is { } value
                && value == after.Scalars.Parameters.GetValueOrDefault(Name(parameter)));
    }

    /// <summary><c>orderId</c> for <c>orderId</c> and <c>path.orderId</c>.</summary>
    private static string Name(LinkParameter parameter) => parameter.Name[(parameter.Name.IndexOf('.') + 1)..];

    private static bool Changes(WorkflowOperation operation) => !operation.Key.Value.StartsWith(Read, StringComparison.Ordinal);
}
