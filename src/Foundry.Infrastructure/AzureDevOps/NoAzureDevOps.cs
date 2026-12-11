using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// No Azure DevOps token configured (<c>foundry.azure-devops.token-path</c> unset): no Azure DevOps repository can be read
/// nor written; the other forges, contract sources and the ZIP do not depend on it.
/// </summary>
internal sealed class NoAzureDevOps : IRepositoryContractsGateway, IRepositoryContractFilesGateway, IPullRequestForgeGateway, IPullRequestMergesGateway, IRepositoryPullRequestsGateway
{
    public ContractDocument? ContractAt(ContractLocation location) => throw new RepositoryUnavailableException(Forge.AzureDevOps);

    public RepositoryFiles? FilesOn(RepositoryBranch branch) => throw new RepositoryUnavailableException(Forge.AzureDevOps);

    public OpenedPullRequest Open(PullRequestDelivery delivery) => throw new ForgeUnavailableException(Forge.AzureDevOps);

    public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest) => throw new ForgeUnavailableException(Forge.AzureDevOps);

    public ForgeMergeResult Merge(PullRequestLocation pullRequest) => throw new ForgeUnavailableException(Forge.AzureDevOps);

    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) => throw new RepositoryUnavailableException(Forge.AzureDevOps);

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) => throw new RepositoryUnavailableException(Forge.AzureDevOps);

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) => throw new RepositoryUnavailableException(Forge.AzureDevOps);
}
