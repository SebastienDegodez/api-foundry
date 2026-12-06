using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Completes the examples of an existing Arazzo (E3.8, E3.4): at most <see cref="MostWorkflows"/> workflows, each step
/// given the first named example of its operation that holds the identifiers the earlier steps' examples propagate to it
/// and the values its criteria ask (reused, never duplicated), else a new example of the technique <c>arazzo</c> with
/// them set, or flagged when none can be. The workflows share the examples designed: one operation, the same values,
/// one example. Of the source descriptions the document declares, the contract stands for one
/// (<see cref="ArazzoSources"/>). Pure and deterministic.
/// </summary>
public static class ArazzoExampleDesigner
{
    internal const int MostWorkflows = 20;

    public static CompletedWorkflows Complete(WrittenWorkflows written, ArazzoContract contract, ValueResolution resolution)
    {
        var designed = new DesignedExamples(contract.Rest, resolution.Renewed());
        designed.Reserve(contract.Workflow.Operations);
        var operations = new SourcedOperations(contract.Workflow.Operations, ArazzoSources.ContractOf(written, contract.Workflow));
        return new CompletedWorkflows(
            written.Workflows.Take(MostWorkflows)
                .Select(workflow => new WorkflowCompletion(operations, designed).Complete(workflow)).ToValueList(),
            designed.Examples());
    }
}
