using Foundry.Domain.Proposal;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.Proposal;

/// <summary>
/// Remembers which team space opened a pull request, so that it alone closes it (<see cref="ClosePullRequestUseCase"/>). One whose number
/// the forge did not give cannot be reached again: it is left to a person.
/// </summary>
public sealed class RememberOpenedPullRequestHandler(IOpenedPullRequestsGateway pullRequests) : IDomainEventHandler<PullRequestOpened>
{
    public async Task HandleAsync(PullRequestOpened domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent.Opened.Pin is { } pin)
        {
            var location = new PullRequestLocation(new PullRequestBranches(domainEvent.Base, domainEvent.Opened.Branch), domainEvent.Opened.Address, pin);
            await pullRequests.RememberAsync(domainEvent.TeamSpaceId, new TeamPullRequest(domainEvent.Origin, location), cancellationToken);
        }
    }
}
