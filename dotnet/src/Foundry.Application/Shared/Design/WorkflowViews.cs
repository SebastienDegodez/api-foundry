using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// A composed workflow as the published read model shows it, whether it comes from a scenario or from a journey: its steps,
/// grounded or flagged, and its document when it is built.
/// </summary>
internal static class WorkflowViews
{
    internal static ScenarioWorkflows.ScenarioWorkflowView View(ScenarioWorkflow workflow, string scenario, string feature, Func<string> document, string builtFrom)
    {
        var built = workflow.Built();
        return new ScenarioWorkflows.ScenarioWorkflowView(
            scenario,
            workflow.Heading.Title.Name,
            feature,
            workflow.Heading.Id.Value,
            built,
            built ? workflow.Heading.Id.File() : string.Empty,
            workflow.Steps.Steps.Select(step => Step(step, workflow)).ToValueList(),
            built ? document() : string.Empty,
            builtFrom);
    }

    private static ScenarioWorkflows.WorkflowStepView Step(ComposedStep step, ScenarioWorkflow workflow)
    {
        var position = step.Heading.Position;
        var text = step.Heading.Text;
        return step.Verdict switch
        {
            GroundedStep grounded => new ScenarioWorkflows.WorkflowStepView(
                position,
                text,
                grounded.Call.Id.Value,
                grounded.Call.Example.Operation.Key.Value,
                grounded.Call.Example.Example.Name,
                grounded.Wiring.Inputs.Inputs.Select(input => new ScenarioWorkflows.StepInputView(input.Parameter.Name, input.Parameter.Place.Code(), input.Output.Producer().Value, input.Output.Name(), input.Output.Origin().Code())).ToValueList(),
                workflow.Steps.Outputs(grounded.Call.Id).Select(output => new ScenarioWorkflows.StepOutputView(output.Name(), output.Expression(), output.Origin().Code())).ToValueList(),
                grounded.Wiring.Criteria.Conditions().ToValueList(),
                string.Empty,
                string.Empty),
            FlaggedStep flagged => new ScenarioWorkflows.WorkflowStepView(position, text, string.Empty, string.Empty, string.Empty, [], [], [], flagged.Flag.Code(), flagged.Detail),
            _ => throw new InvalidOperationException("Unknown step verdict: " + step.Verdict),
        };
    }
}
