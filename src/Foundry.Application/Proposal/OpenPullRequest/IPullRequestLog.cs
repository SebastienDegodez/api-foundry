namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where the opening of a pull request says what went wrong after the forge opened it (the Java
/// <c>System.Logger</c> of <c>OpenPullRequestHandler</c> and <c>PullRequestTrace</c>); the opening stands. It names the
/// proposal and the failure's message, worded by <see cref="PullRequestLogTexts"/>.
/// </summary>
public interface IPullRequestLog
{
    /// <summary>The team's rule of automatic merge could not take the pull request opened.</summary>
    void AutomaticMergeNotTaken(string proposalId, string? failure);

    /// <summary>The journal could not keep the pull request opened.</summary>
    void JournalNotKept(string proposalId, string? failure);
}
