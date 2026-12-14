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

    public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(new RepositoryUnavailableException(Forge.AzureDevOps));

    public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
        ValueTask.FromException<RepositoryFiles?>(new RepositoryUnavailableException(Forge.AzureDevOps));

    public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<OpenPullRequest>>(new RepositoryUnavailableException(Forge.AzureDevOps));

    public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<PullRequestContract>>(new RepositoryUnavailableException(Forge.AzureDevOps));

    public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        ValueTask.FromException<PullRequestOutcome?>(new RepositoryUnavailableException(Forge.AzureDevOps));

    public ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromException<OpenedPullRequest>(new ForgeUnavailableException(Forge.AzureDevOps));

    public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromException<ForgePullRequestStatus>(new ForgeUnavailableException(Forge.AzureDevOps));

    public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromException<ForgeMergeResult>(new ForgeUnavailableException(Forge.AzureDevOps));
}
