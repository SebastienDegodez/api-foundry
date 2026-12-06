using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The lifecycles <c>state.transitions v1</c> reads in a contract, in contract order, and what it left (E3.5): the state
/// fields past the bound (<c>lifecycle</c>), the lifecycles whose examples were not all compared (<c>pair</c>).
/// </summary>
public sealed record Lifecycles(ValueList<Lifecycle> Items, WorkflowOmissions Omissions)
{
    /// <summary>
    /// Their coverage in transitions, with the transitions the team declares (E3.5); a declared transition no lifecycle
    /// takes is not possible.
    /// </summary>
    public LifecycleCoverage Coverage(DeclaredTransitions declared) =>
        Items.Select(lifecycle => lifecycle.Coverage(declared.Of(lifecycle, Items)))
            .Aggregate(LifecycleCoverage.None(), (sum, other) => sum.Plus(other));
}
