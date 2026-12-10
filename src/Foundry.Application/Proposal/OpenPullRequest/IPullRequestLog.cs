namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where the opening of a pull request says what went wrong after the forge opened it; the opening stands. It
/// names the proposal and the failure's message, worded by <see cref="PullRequestLogTexts"/>.
/// </summary>
public interface IPullRequestLog
{
    /// <summary>The team's rule of automatic merge could not take the pull request opened.</summary>
    void AutomaticMergeNotTaken(string proposalId, string? failure);

    /// <summary>The journal could not keep the pull request opened.</summary>
    void JournalNotKept(string proposalId, string? failure);

    /// <summary>The delivered examples journal could not keep the examples of the pull request opened (FR-104).</summary>
    void DeliveredExamplesNotKept(string proposalId, string? failure);

    /// <summary>The forge did not pin the pull request opened: its examples are not kept, nothing could follow it (FR-104).</summary>
    void DeliveredExamplesNotPinned(string proposalId);
}
