using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The translation of the plain records of Test design's published workflows into the read models of Shared, shared by the
/// workflow compositions of Proposal and decision (§11 Isolation). Translation only: no decision.
/// </summary>
internal static class PublishedWorkflowTranslation
{
    internal static ScenarioWorkflows.ScenarioWorkflowView ToWorkflow(PublishedScenarioWorkflows.ScenarioWorkflowView view) => new(
        view.Scenario,
        view.Name,
        view.Feature,
        view.WorkflowId,
        view.Built,
        view.File,
        view.Steps.Select(ToStep).ToValueList(),
        view.Document,
        view.BuiltFrom);

    internal static ScenarioWorkflows.UnreadView ToUnread(PublishedScenarioWorkflows.UnreadView unread) => new(unread.Kind, unread.Count);

    private static ScenarioWorkflows.WorkflowStepView ToStep(PublishedScenarioWorkflows.WorkflowStepView step) => new(
        step.Position,
        step.Text,
        step.StepId,
        step.Operation,
        step.Example,
        step.Inputs.Select(input => new ScenarioWorkflows.StepInputView(input.Parameter, input.In, input.FromStep, input.Output, input.Origin)).ToValueList(),
        step.Outputs.Select(output => new ScenarioWorkflows.StepOutputView(output.Name, output.Expression, output.Origin)).ToValueList(),
        step.Criteria,
        step.Flag,
        step.Detail);
}
