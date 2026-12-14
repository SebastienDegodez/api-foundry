using Foundry.Domain.Proposal;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: traces in the team space's decision journal the pull request a person opened (E1.5, E1.13, PRD §11 Audit), and
/// keeps each example it delivers (FR-104). Synchronous and best-effort: whatever a journal cannot keep is logged, and the
/// opening stands.
/// </summary>
public interface IPullRequestTrace
{
    void Trace(DomainProposal proposal, OpenPullRequestCommand command, OpenedPullRequest opened, PullRequestBranches branches,
        ProposedFiles files);
}
