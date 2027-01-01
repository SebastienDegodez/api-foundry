using Foundry.Application.Shared;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ClosePullRequestCommand"/>: the person needs the right that opening it needed, on the API of its proposal, on the whole
/// team space or on its settings. One asked for elsewhere is not found here. Closing it again changes nothing; once merged, it is refused.
/// </summary>
public sealed class ClosePullRequestUseCase(IOpenedPullRequestsGateway pullRequests, IPullRequestMergesGateway forge, IUserAuthorization user)
{
    public async Task HandleAsync(ClosePullRequestCommand command, CancellationToken cancellationToken)
    {
        user.RequireReviewer();
        user.RequireTeamMember(command.TeamSpaceId);
        if (await pullRequests.FindAsync(command.TeamSpaceId, command.PullRequest, cancellationToken) is not { } opened || opened.Origin.Kind != command.Kind)
        {
            throw new PullRequestNotFoundException(command.TeamSpaceId, command.PullRequest);
        }

        opened.Origin.RequireRightOf(user, command.TeamSpaceId);
        if (!await forge.CloseAsync(opened.Location, cancellationToken))
        {
            throw new PullRequestMergedException(opened.Location.Address());
        }
    }
}
