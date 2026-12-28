using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveOpenedTeamFolderPullRequestQuery"/> (E5.3, E1.5): the edit is revised again from the team
/// folder as its pull request was (file reads only, no AI, no Microcks), which gives the branch of the revised file; the
/// forge is then asked for the pull request opened on the base repository from that branch
/// (<see cref="OpenedPullRequestNotFoundException"/> when it holds none). Nothing is written.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveOpenedTeamFolderPullRequestUseCase(ITeamFolderRevisionSources sources, IPullRequestForgeGateway forge, IUserAuthorization user)
{
    public async ValueTask<OpenedPullRequest> HandleAsync(RetrieveOpenedTeamFolderPullRequestQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var revision = await query.Change.Edit.RevisedByAsync(sources, query.TeamSpaceId, cancellationToken);
        var branch = new RevisedFile(new DocumentPath(revision.Path), new FileRevision(revision.Current, revision.Revised)).Branch();
        var address = await forge.AddressOfAsync(query.Change.Base.Repository, branch, cancellationToken)
            ?? throw new OpenedPullRequestNotFoundException(branch.Value);
        return new OpenedPullRequest(address, branch);
    }
}
