using Foundry.Application.Shared;
namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DownloadContractLinksQuery"/> (E3.7): the workflows are composed and the contract patched again from
/// the same uploads; the patched contract leaves only when a link is still added and its SHA-256 is the one previewed, else
/// <see cref="ContractLinksOutdatedException"/>. Nothing is written.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class DownloadContractLinksUseCase(IScenarioWorkflowComposition composition, IContractLinkProposals links, IUserAuthorization user)
{
    public async ValueTask<ContractLinksFile> DownloadAsync(DownloadContractLinksQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var workflows = await composition.ScenarioAsync(query.TeamSpaceId, query.Contract, query.Features, cancellationToken);
        var deduced = workflows.DeducedLinks;
        var patch = ContractLinksPatches.Of(
            query.Contract,
            deduced,
            deduced.Count == 0 ? ProposedContractLinks.Unasked(query.Contract.Content) : await links.ProposeAsync(query.Contract.Content, ContractLinksPatches.Proposable(deduced), cancellationToken));
        return new ContractLinksFile(query.Contract.Name, patch.AsPreviewed(query.Contract.Name, query.Previewed));
    }
}
