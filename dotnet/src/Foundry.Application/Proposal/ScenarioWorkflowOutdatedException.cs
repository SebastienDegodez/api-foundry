namespace Foundry.Application.Proposal;

/// <summary>
/// The scenarios no longer give the workflow of that id the person previewed (its features, the contract or the team's
/// mappings changed, or none gives it): nothing is delivered (E1.10), the person previews again.
/// </summary>
public sealed class ScenarioWorkflowOutdatedException : Exception
{
    public ScenarioWorkflowOutdatedException(string workflowId)
        : base("The workflow " + workflowId + " changed since it was previewed")
    {
        WorkflowId = workflowId;
    }

    public string WorkflowId { get; }
}
