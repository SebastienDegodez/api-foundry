using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Published service of Test design (FR-301): the pull requests open on a repository bound to a team space, the contract
/// files one of them changes read at its head as plain text, and the outcome of one that is no longer open, through
/// <see cref="IRepositoryPullRequestsGateway"/>. Only a repository an administrator bound to a team space is read (access
/// to repositories denied by default).
/// </summary>
public sealed class PullRequestContracts(IRepositoryPullRequestsGateway forge)
{
    /// <summary>The pull requests open on this repository.</summary>
    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) => forge.OpenOn(repository);

    /// <summary>The contract files this pull request changes, read at its head commit.</summary>
    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) => forge.ContractsOf(repository, pullRequest);

    /// <summary>What became of this pull request; none when the forge cannot tell.</summary>
    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) => forge.OutcomeOf(repository, number);
}
