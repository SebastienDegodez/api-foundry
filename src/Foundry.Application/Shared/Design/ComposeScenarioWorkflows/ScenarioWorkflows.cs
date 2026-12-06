using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Published read model: the workflow of each scenario, built or not, and what was not read (E3.1 to E3.4). Evolution rule:
/// additions only.
/// </summary>
public sealed record ScenarioWorkflows(ValueList<ScenarioWorkflows.ScenarioWorkflowView> Workflows, ValueList<ScenarioWorkflows.UnreadView> Unread, ValueList<ScenarioWorkflows.DeducedLinkView> DeducedLinks)
{
    /// <summary>
    /// The workflow of one scenario: its reference, name and feature, its id, whether it is built (every step grounded), its
    /// file and document when it is, and its steps; what it is built from: <c>gherkin</c> (a scenario),
    /// <c>state-transitions</c> (a path of a lifecycle, E3.5) or <c>traffic</c> (a journey of correlated traffic, E3.1).
    /// </summary>
    public sealed record ScenarioWorkflowView(string Scenario, string Name, string Feature, string WorkflowId, bool Built, string File, ValueList<WorkflowStepView> Steps, string Document, string BuiltFrom);

    /// <summary>
    /// One step, in scenario order from 1: its text, and either its step id, operation, example, chained inputs, outputs and
    /// success criteria, or its flag and what the flag names.
    /// </summary>
    public sealed record WorkflowStepView(int Position, string Text, string StepId, string Operation, string Example, ValueList<StepInputView> Inputs, ValueList<StepOutputView> Outputs, ValueList<string> Criteria, string Flag, string Detail);

    /// <summary>
    /// A parameter of a step fed by the output of an earlier step, and the origin of the link that feeds it: <c>contract</c>,
    /// <c>dictionary</c> or <c>location</c> (E3.4).
    /// </summary>
    public sealed record StepInputView(string Parameter, string In, string FromStep, string Output, string Origin);

    /// <summary>An output of a step, its runtime expression and the origin of its link.</summary>
    public sealed record StepOutputView(string Name, string Expression, string Origin);

    /// <summary>
    /// A link deduced from the <c>Location</c> header the traffic shows that a built workflow chains (E3.4, E3.7): the
    /// operation whose response gives it and the status of that response, the operation it leads to and its
    /// <c>operationId</c> (empty when it has no plain one), the value of each parameter and how many observed calls it is
    /// deduced from.
    /// </summary>
    public sealed record DeducedLinkView(string Operation, string Status, string Target, string TargetId, ValueList<LinkParameterView> Parameters, int Calls);

    /// <summary>A parameter of a link and its runtime expression.</summary>
    public sealed record LinkParameterView(string Name, string Expression);

    /// <summary>What was not read, by kind (<c>feature</c>, <c>scenario</c>, <c>pattern</c>, <c>match</c>, <c>capture</c>).</summary>
    public sealed record UnreadView(string Kind, int Count);
}
