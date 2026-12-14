namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadContractLinksQuery"/> (E3.7): the workflows are composed and the contract patched again from
/// the same uploads; the patched contract leaves only when a link is still added and its SHA-256 is the one previewed, else
/// <see cref="ContractLinksOutdatedException"/>. Nothing is written.
/// </summary>
public sealed class DownloadContractLinksUseCase(PreviewScenarioWorkflowsUseCase preview)
{
    public async ValueTask<ContractLinksFile> DownloadAsync(DownloadContractLinksQuery query, CancellationToken cancellationToken)
    {
        var workflows = await preview.WorkflowsAsync(query.TeamSpaceId, query.Contract, query.Features, cancellationToken);
        var patch = await preview.PatchAsync(query.Contract, workflows.DeducedLinks, cancellationToken);
        return new ContractLinksFile(query.Contract.Name, patch.AsPreviewed(query.Contract.Name, query.Previewed));
    }
}
