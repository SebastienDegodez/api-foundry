using Foundry.Application.Shared;

namespace Foundry.Application.Proposal;

/// <summary>Handles <see cref="ClosePullRequestCommand"/>.</summary>
public sealed class ClosePullRequestUseCase(IOpenedPullRequestsGateway pullRequests, IPullRequestMergesGateway forge, IUserAuthorization user)
{
    public Task HandleAsync(ClosePullRequestCommand command, CancellationToken cancellationToken)
    {
        _ = (pullRequests, forge, user);
        return Task.CompletedTask;
    }
}
