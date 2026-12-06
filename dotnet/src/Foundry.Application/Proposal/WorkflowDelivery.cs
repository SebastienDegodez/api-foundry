using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The delivery of an Arazzo workflow built from a scenario, a lifecycle or correlated traffic (E3.3, E1.10): its file
/// <c>arazzo/&lt;id&gt;.arazzo.yaml</c> as the one delivered file, the uploaded contract as the contract of the delivery, so
/// that the checks of E1.10 read the workflow beside the operations it calls.
/// </summary>
internal sealed record WorkflowDelivery(ScenarioWorkflows.ScenarioWorkflowView Workflow, ContractDocument Contract)
{
    internal const string Version = "1.0.0";

    internal DeliveryCandidate Candidate()
    {
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of(Workflow.WorkflowId, Version), new FileStem(Workflow.WorkflowId)),
            new ProposedFiles([new ProposedFile(Workflow.File, Workflow.Document)]),
            new CoverageReport([]));
        return new DeliveryCandidate(
            new DeliveryContent(content, new PullRequestText(Workflow.File, "Arazzo workflow built from " + Origin(Workflow.BuiltFrom) + ": " + Workflow.File)),
            new SourceContract(Contract.Name, Contract.Content));
    }

    /// <summary>What the workflow is built from, in the words of its pull request.</summary>
    internal static string Origin(string builtFrom) => builtFrom switch
    {
        "traffic" => "correlated traffic",
        "state-transitions" => "a resource lifecycle",
        _ => "a Gherkin scenario",
    };

    /// <summary>The file's name without its folder: <c>payer-une-commande.arazzo.yaml</c>.</summary>
    internal string FileName() => Workflow.File[(Workflow.File.LastIndexOf('/') + 1)..];
}
