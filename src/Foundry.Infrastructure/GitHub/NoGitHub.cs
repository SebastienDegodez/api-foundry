using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// No GitHub App configured (<c>foundry.github-app.id</c> unset): no repository can be read nor written; the other
/// contract sources and the ZIP do not depend on it.
/// </summary>
internal sealed class NoGitHub : IRepositoryContractsGateway, IRepositoryContractFilesGateway, IPullRequestForgeGateway, IPullRequestMergesGateway, IRepositoryPullRequestsGateway
{
    public ContractDocument? ContractAt(ContractLocation location) => throw new RepositoryUnavailableException(Forge.GitHub);

    public RepositoryFiles? FilesOn(RepositoryBranch branch) => throw new RepositoryUnavailableException(Forge.GitHub);

    public OpenedPullRequest Open(PullRequestDelivery delivery) => throw new ForgeUnavailableException(Forge.GitHub);

    public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest) => throw new ForgeUnavailableException(Forge.GitHub);

    public ForgeMergeResult Merge(PullRequestLocation pullRequest) => throw new ForgeUnavailableException(Forge.GitHub);

    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) => throw new RepositoryUnavailableException(Forge.GitHub);

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) => throw new RepositoryUnavailableException(Forge.GitHub);

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) => throw new RepositoryUnavailableException(Forge.GitHub);
}
