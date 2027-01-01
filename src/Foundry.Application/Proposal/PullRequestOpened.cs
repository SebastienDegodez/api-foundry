using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.Proposal;

/// <summary>
/// Domain event (E1.5, E1.9, E2.10): a team space opened a pull request on a forge, onto that base. The API is the one of the proposal
/// it delivers, none when it changes a contract or the folder of the team space. The entry point reads the opening back with the query of
/// its command; <see cref="RememberOpenedPullRequestHandler"/> remembers whose it is.
/// </summary>
public sealed record PullRequestOpened(TeamSpaceId TeamSpaceId, ApiName? Api, RepositoryBranch Base, OpenedPullRequest Opened) : IDomainEvent;
