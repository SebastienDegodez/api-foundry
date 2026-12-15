using Foundry.SharedKernel.Events;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published event (E1.5, E1.9, E2.10): Foundry opened a pull request on a forge, on the branch it computed, at that address.
/// No context needs to react yet; the entry point reads the opening back with the query of its command.
/// </summary>
public sealed record PullRequestOpened(string Branch, string Url) : IDomainEvent;
