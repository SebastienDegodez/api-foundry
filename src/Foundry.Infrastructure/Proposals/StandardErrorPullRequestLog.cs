using Foundry.Application.Proposal;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The pull request log of the instance: a warning on the standard error, for the operator, worded by
/// <see cref="PullRequestLogTexts"/>, every value made printable there.
/// </summary>
internal sealed class StandardErrorPullRequestLog : IPullRequestLog
{
    // Stryker disable all : operator log, read by no behaviour (Sebastien, 2026-12-06)
    public void AutomaticMergeNotTaken(string proposalId, string? failure) =>
        StoreFiles.Warn(PullRequestLogTexts.AutomaticMergeNotTaken(proposalId, failure));

    public void JournalNotKept(string proposalId, string? failure) => StoreFiles.Warn(PullRequestLogTexts.JournalNotKept(proposalId, failure));

    public void DeliveredExamplesNotKept(string proposalId, string? failure) =>
        StoreFiles.Warn(PullRequestLogTexts.DeliveredExamplesNotKept(proposalId, failure));

    public void DeliveredExamplesNotPinned(string proposalId) => StoreFiles.Warn(PullRequestLogTexts.DeliveredExamplesNotPinned(proposalId));
    // Stryker restore all
}
