namespace Foundry.Domain.Design;

/// <summary>The workflow of one scenario: its heading and its steps.</summary>
public sealed record ScenarioWorkflow(WorkflowHeading Heading, WorkflowSteps Steps)
{
    public bool Built() => Steps.Built();
}
