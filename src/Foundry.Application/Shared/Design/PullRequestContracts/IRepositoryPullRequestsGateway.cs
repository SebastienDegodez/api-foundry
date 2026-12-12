using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: the pull requests of a repository a team space is bound to, read on its forge (FR-301): those open, the contract
/// files one of them changes, read at its head commit as plain text, and what became of one that is no longer listed
/// open. Refused with <see cref="RepositoryUnavailableException"/> when the forge has no gateway or does not answer.
/// </summary>
public interface IRepositoryPullRequestsGateway
{
    /// <summary>The pull requests open on this repository, drafts included, whatever their target branch.</summary>
    IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository);

    /// <summary>The contract files this pull request changes, read at its head commit as plain text.</summary>
    IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest);

    /// <summary>What became of this pull request; none when the forge cannot tell.</summary>
    PullRequestOutcome? OutcomeOf(RepositoryName repository, int number);
}
