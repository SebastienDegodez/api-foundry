using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Finds the paths of a lifecycle (E3.5): from each start, the described transitions in their order, a state never
/// visited twice, until no transition leads to a state not yet visited; a path follows at least one transition. At most
/// <see cref="MostPaths"/> paths, <see cref="MostTransitions"/> transitions a path and <see cref="MostSteps"/>
/// transitions tried in all; when a bound stops the search, <c>path</c> is counted 1.
/// </summary>
internal sealed class PathSearch
{
    internal const int MostPaths = 20;
    internal const int MostTransitions = 19;
    internal const int MostSteps = 1_000;

    private const string PathKind = "path";

    private readonly DescribedTransitions transitions;
    private readonly SearchBudget budget = new(MostSteps);

    internal PathSearch(DescribedTransitions transitions)
    {
        this.transitions = transitions;
    }

    internal LifecyclePaths From(LifecycleStarts starts)
    {
        var found = starts.Starts.Select(LifecyclePath.From).SelectMany(Extended).Take(MostPaths + 1).ToList();
        var bounded = found.Count > MostPaths || budget.Exhausted() || found.Any(Cut);
        return new LifecyclePaths(found.Take(MostPaths).ToValueList(), new WorkflowOmission(PathKind, bounded ? 1 : 0));
    }

    private IEnumerable<LifecyclePath> Extended(LifecyclePath path)
    {
        var next = Open(path).Where(_ => path.Transitions.Count < MostTransitions).Where(_ => budget.Spend()).ToList();
        return new[] { path }.Where(_ => next.Count == 0).Where(ended => ended.Moves())
            .Concat(next.SelectMany(transition => Extended(path.Then(transition))));
    }

    /// <summary>The transitions that leave where it ends to a state it does not visit.</summary>
    private List<DescribedTransition> Open(LifecyclePath path) =>
        transitions.Leaving(path.End()).Where(transition => !path.Visits(transition.Transition.To)).ToList();

    /// <summary>Whether the bound on its transitions stopped it before its end.</summary>
    private bool Cut(LifecyclePath path) => path.Transitions.Count == MostTransitions && Open(path).Count > 0;
}
