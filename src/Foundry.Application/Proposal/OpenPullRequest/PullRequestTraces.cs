using Foundry.Domain.Proposal;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What the trace of the pull request a person opened decides (E1.5, E1.13, PRD §11 Audit, FR-104): the ruling every item of
/// the frozen snapshot is journaled with, in the name of the person who opened it, the pull request's address as reason, and
/// the opening each delivered example is kept with. <see cref="OpenPullRequestUseCase"/> awaits the journals and logs
/// whatever they could not keep; the opening stands.
/// </summary>
internal static class PullRequestTraces
{
    internal static Ruling RulingOf(OpenPullRequestCommand command, OpenedPullRequest opened, DateTimeOffset now) =>
        new(Verdict.PullRequestOpened(new DecisionReason(opened.Address.OriginalString)), new DecisionStamp(command.OpenedBy, now));

    /// <summary>A pull request the forge did not pin cannot be followed: it has no opening, its examples are not kept.</summary>
    internal static PullRequestOpening? OpeningOf(OpenedPullRequest opened, PullRequestBranches branches, DateTimeOffset now) =>
        opened.Pin is { } pin ? new PullRequestOpening(new PullRequestLocation(branches, opened.Address, pin), now) : null;

    internal static IEnumerable<ExamplePullRequestOpened> Delivered(DomainProposal proposal, OpenPullRequestCommand command, PullRequestOpening opening,
        IReadOnlyList<ProposalItemDecided> decisions, ExampleStatuses statuses) =>
        proposal.ExamplesOpened(opening, ItemReviewers.Of(command.ProposalId, decisions), statuses);
}
