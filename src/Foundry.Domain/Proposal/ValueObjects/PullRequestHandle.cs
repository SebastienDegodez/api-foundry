namespace Foundry.Domain.Proposal;

/// <summary>How a pull request Foundry opened is reached (E1.5, E4.3): its address, and the number and head commit that pin it.</summary>
public sealed record PullRequestHandle(Uri Address, PullRequestPin Pin);
