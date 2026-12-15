using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// A composed workflow as the published read model shows it, whether it comes from a scenario or from a journey: its steps,
/// grounded or flagged, and its document when it is built.
/// </summary>
internal static class WorkflowViews
{
    internal static PublishedScenarioWorkflows.ScenarioWorkflowView View(ScenarioWorkflow workflow, string scenario, string feature, Func<string> document, string builtFrom)
    {
        var built = workflow.Built();
        return new PublishedScenarioWorkflows.ScenarioWorkflowView(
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

    /// <summary>A deduced link as the published read model shows it: its producer, the success code it answers, its target.</summary>
    internal static PublishedScenarioWorkflows.DeducedLinkView Deduced(DeducedLink deduced, WorkflowContract contract)
    {
        var link = deduced.Link.Link.Link;
        var producer = deduced.Link.Operation;
        // Stryker disable once Linq : a deduced link's producer is an operation of this contract (LocationLinks.Deduce matches its templates), First never misses
        return new PublishedScenarioWorkflows.DeducedLinkView(
            producer.Value,
            contract.Operations.Operations.FirstOrDefault(operation => operation.Key.Equals(producer))?.Facts.Behaviour.Answer.Success is { } success
                ? success.Code.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : string.Empty,
            link.Target.Operation?.Value ?? string.Empty,
            link.Target.Identifier ?? string.Empty,
            link.Parameters.Select(parameter => new PublishedScenarioWorkflows.LinkParameterView(parameter.Name, parameter.Expression)).ToValueList(),
            deduced.Calls);
    }

    private static PublishedScenarioWorkflows.WorkflowStepView Step(ComposedStep step, ScenarioWorkflow workflow)
    {
        var position = step.Heading.Position;
        var text = step.Heading.Text;
        return step.Verdict switch
        {
            GroundedStep grounded => new PublishedScenarioWorkflows.WorkflowStepView(
                position,
                text,
                grounded.Call.Id.Value,
                grounded.Call.Example.Operation.Key.Value,
                grounded.Call.Example.Example.Name,
                grounded.Wiring.Inputs.Inputs.Select(input => new PublishedScenarioWorkflows.StepInputView(input.Parameter.Name, input.Parameter.Place.Code(), input.Output.Producer().Value, input.Output.Name(), input.Output.Origin().Code())).ToValueList(),
                workflow.Steps.Outputs(grounded.Call.Id).Select(output => new PublishedScenarioWorkflows.StepOutputView(output.Name(), output.Expression(), output.Origin().Code())).ToValueList(),
                grounded.Wiring.Criteria.Conditions().ToValueList(),
                string.Empty,
                string.Empty),
            FlaggedStep flagged => new PublishedScenarioWorkflows.WorkflowStepView(position, text, string.Empty, string.Empty, string.Empty, [], [], [], flagged.Flag.Code(), flagged.Detail),
            // Stryker disable once String : exception message of a verdict no step has
            _ => throw new InvalidOperationException("Unknown step verdict: " + step.Verdict),
        };
    }
}
