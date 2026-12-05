namespace Foundry.Domain.Proposal;

/// <summary>
/// Gateway given to <c>approve</c>: « Write the pull request text of this proposal. » Its language and wording are
/// the team space's and the entry point's; the proposal freezes it when nobody edited the description (E1.10).
/// </summary>
public interface IPullRequestWriter
{
    PullRequestText Write(Proposal proposal);
}
