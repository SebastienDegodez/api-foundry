using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Composes one Arazzo workflow per path of each lifecycle (E3.5, E3.1 to E3.4): its steps the start's operation, then
/// each transition's, grounded as the steps of a scenario (<see cref="StepGrounding"/>: links of three sources, a
/// coherent named example, the state as success criterion, nothing invented); its id <c>&lt;field&gt;-&lt;state&gt;-&lt;state&gt;…</c>,
/// free among the ids taken; its title <c>&lt;field&gt;: &lt;state&gt; → &lt;state&gt;…</c>; its reference
/// <c>state-transitions#&lt;id&gt;</c>. Pure and deterministic.
/// </summary>
public static class LifecycleComposer
{
    private const string Source = "state-transitions";
    private const string Separator = "-";

    /// <summary>
    /// The workflows of the paths of these lifecycles, their ids free among those taken, and what was left: the
    /// lifecycles' omissions and the paths past the bounds.
    /// </summary>
    public static ComposedWorkflows Compose(Lifecycles lifecycles, LinkedContract contract, IReadOnlyCollection<string> taken)
    {
        var ids = new WorkflowIds(taken, "lifecycle");
        var found = lifecycles.Items.Select(lifecycle => lifecycle.Graph.Paths()).ToList();
        var workflows = Enumerable.Range(0, found.Count)
            .Select(index => found[index].Paths.Select(path => Workflow(lifecycles.Items[index].Field, path, contract, ids)))
            .SelectMany(stream => stream).ToList();
        return new ComposedWorkflows(
            workflows.ToValueList(),
            new WorkflowOmissions(
                lifecycles.Omissions.Omissions.Concat(
                    new[] { new WorkflowOmission("path", (int)found.LongCount(paths => paths.Omission.Count > 0)) })));
    }

    private static ScenarioWorkflow Workflow(StateField field, LifecyclePath path, LinkedContract contract, WorkflowIds ids)
    {
        var grounding = new StepGrounding(contract);
        var steps = path.Steps(field);
        var texts = path.Texts();
        foreach (var index in Enumerable.Range(0, steps.Count))
        {
            grounding.Ground(new StepHeading(index + 1, texts[index]), steps[index]);
        }

        var id = ids.Next(field.Name + Separator + string.Join(Separator, path.States()));
        return new ScenarioWorkflow(
            new WorkflowHeading(
                new ScenarioTitle(new ScenarioReference(Source, id.Value), field.Name + ": " + string.Join(" → ", path.States())),
                id),
            new WorkflowSteps(grounding.Steps()));
    }
}
