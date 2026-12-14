using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// What <see cref="ReadArazzoExamplesQuery"/> answers for each step of an existing Arazzo (E3.8): the document's name,
/// whether a proposal of new examples was submitted, each workflow with its steps, and the workflows not read.
/// </summary>
public sealed record ArazzoExamplesViewModel(string File, bool Submitted, ValueList<ArazzoExamplesViewModel.ArazzoWorkflowView> Workflows, int UnreadWorkflows)
{
    /// <summary>A workflow of the document and what each of its steps is given.</summary>
    public sealed record ArazzoWorkflowView(string WorkflowId, ValueList<ArazzoStepView> Steps);

    /// <summary>
    /// A step: its rank from 1, its <c>stepId</c>, its operation (<c>GET /orders/{orderId}</c>), its example's name and
    /// whether it is <c>reused</c> or <c>designed</c>, the values it takes from the earlier steps; or, flagged, its flag
    /// (<c>NoOperation</c>) and what the flag names. The fields of the other case are empty.
    /// </summary>
    public sealed record ArazzoStepView(
        int Position, string StepId, string Operation, string Example, string Reuse, ValueList<PropagatedView> Values, string Flag, string Detail);

    /// <summary>A parameter, the expression that feeds it (<c>$steps.createOrder.outputs.orderId</c>) and the value it takes.</summary>
    public sealed record PropagatedView(string Parameter, string Expression, string Value);
}
