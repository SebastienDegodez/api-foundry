using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Translates the composed workflow read model of Test design (Shared) into the plain records of its published interfaces,
/// element by element and in the same order.
/// </summary>
internal static class PublishedWorkflowViews
{
    internal static PublishedScenarioWorkflows Scenario(ScenarioWorkflows workflows) => new(
        workflows.Workflows.Select(Workflow).ToValueList(),
        workflows.Unread.Select(Unread).ToValueList(),
        workflows.DeducedLinks.Select(Link).ToValueList());

    internal static PublishedScenarioWorkflows.ScenarioWorkflowView Workflow(ScenarioWorkflows.ScenarioWorkflowView view) => new(
        view.Scenario,
        view.Name,
        view.Feature,
        view.WorkflowId,
        view.Built,
        view.File,
        view.Steps.Select(Step).ToValueList(),
        view.Document,
        view.BuiltFrom);

    internal static PublishedScenarioWorkflows.UnreadView Unread(ScenarioWorkflows.UnreadView unread) => new(unread.Kind, unread.Count);

    private static PublishedScenarioWorkflows.WorkflowStepView Step(ScenarioWorkflows.WorkflowStepView step) => new(
        step.Position,
        step.Text,
        step.StepId,
        step.Operation,
        step.Example,
        step.Inputs.Select(input => new PublishedScenarioWorkflows.StepInputView(input.Parameter, input.In, input.FromStep, input.Output, input.Origin)).ToValueList(),
        step.Outputs.Select(output => new PublishedScenarioWorkflows.StepOutputView(output.Name, output.Expression, output.Origin)).ToValueList(),
        step.Criteria,
        step.Flag,
        step.Detail);

    private static PublishedScenarioWorkflows.DeducedLinkView Link(ScenarioWorkflows.DeducedLinkView link) => new(
        link.Operation,
        link.Status,
        link.Target,
        link.TargetId,
        link.Parameters.Select(parameter => new PublishedScenarioWorkflows.LinkParameterView(parameter.Name, parameter.Expression)).ToValueList(),
        link.Calls);
}
