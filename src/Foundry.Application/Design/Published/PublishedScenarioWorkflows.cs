using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published read model of Test design: the workflow of each scenario, built or not, and what was not read (E3.1 to E3.4),
/// and the links deduced from traffic that a built workflow chains (E3.4, E3.7). Only plain records. Evolution rule:
/// additions only.
/// </summary>
public sealed record PublishedScenarioWorkflows(
    ValueList<PublishedScenarioWorkflows.ScenarioWorkflowView> Workflows,
    ValueList<PublishedScenarioWorkflows.UnreadView> Unread,
    ValueList<PublishedScenarioWorkflows.DeducedLinkView> DeducedLinks)
{
    /// <summary>
    /// The workflow of one scenario: its reference, name and feature, its id, whether it is built (every step grounded), its
    /// file and document when it is, and its steps; what it is built from: <c>gherkin</c>, <c>state-transitions</c> or
    /// <c>traffic</c>.
    /// </summary>
    public sealed record ScenarioWorkflowView(string Scenario, string Name, string Feature, string WorkflowId, bool Built, string File, ValueList<WorkflowStepView> Steps, string Document, string BuiltFrom);

    /// <summary>One step, in scenario order from 1: its text, and either its grounding or its flag and what the flag names.</summary>
    public sealed record WorkflowStepView(int Position, string Text, string StepId, string Operation, string Example, ValueList<StepInputView> Inputs, ValueList<StepOutputView> Outputs, ValueList<string> Criteria, string Flag, string Detail);

    /// <summary>A parameter of a step fed by the output of an earlier step, and the origin of the link that feeds it.</summary>
    public sealed record StepInputView(string Parameter, string In, string FromStep, string Output, string Origin);

    /// <summary>An output of a step, its runtime expression and the origin of its link.</summary>
    public sealed record StepOutputView(string Name, string Expression, string Origin);

    /// <summary>A link deduced from the <c>Location</c> header the traffic shows, and how many observed calls it is deduced from.</summary>
    public sealed record DeducedLinkView(string Operation, string Status, string Target, string TargetId, ValueList<LinkParameterView> Parameters, int Calls);

    /// <summary>A parameter of a link and its runtime expression.</summary>
    public sealed record LinkParameterView(string Name, string Expression);

    /// <summary>What was not read, by kind.</summary>
    public sealed record UnreadView(string Kind, int Count);
}
