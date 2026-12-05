namespace Foundry.Domain.Proposal;

/// <summary>
/// Gateway given to <c>approve</c>: « Write the pull request text of this proposal. » Its language and wording are
/// the team space's and the entry point's; the proposal freezes it when nobody edited the description (E1.10).
/// </summary>
/// <remarks>
/// Kept in Domain on purpose: the proposal receives the writer as a parameter of <c>approve</c>, and Domain cannot reference Application, so a port declared there could not be named
/// by an aggregate method.
/// </remarks>
public interface IPullRequestWriter
{
    PullRequestText Write(Proposal proposal);
}
