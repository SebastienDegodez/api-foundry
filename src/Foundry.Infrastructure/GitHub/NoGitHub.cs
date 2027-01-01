using Foundry.Application.Design.Published;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// No GitHub App configured (<c>foundry.github-app.id</c> unset): no repository can be read nor written; the other
/// contract sources and the ZIP do not depend on it.
/// </summary>
internal sealed class NoGitHub : IRepositoryContractsGateway, IRepositoryContractFilesGateway, IForgePullRequests, IPullRequestMergesGateway, IRepositoryPullRequestsGateway
{
    public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
        ValueTask.FromException<ContractDocument?>(new RepositoryUnavailableException(Forge.GitHub));

    public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
        ValueTask.FromException<RepositoryFiles?>(new RepositoryUnavailableException(Forge.GitHub));

    public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<OpenPullRequest>>(new RepositoryUnavailableException(Forge.GitHub));

    public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromException<IReadOnlyList<PullRequestContract>>(new RepositoryUnavailableException(Forge.GitHub));

    public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        ValueTask.FromException<PullRequestOutcome?>(new RepositoryUnavailableException(Forge.GitHub));

    public ValueTask<OpenedPullRequest> OpenAsync(PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromException<OpenedPullRequest>(new ForgeUnavailableException(Forge.GitHub));

    public ValueTask<Uri?> UpdateAsync(PullRequestDelivery delivery, CancellationToken cancellationToken) =>
        ValueTask.FromException<Uri?>(new ForgeUnavailableException(Forge.GitHub));

    public ValueTask<Uri?> AddressOfAsync(RepositoryName repository, BranchName head, CancellationToken cancellationToken) =>
        ValueTask.FromException<Uri?>(new ForgeUnavailableException(Forge.GitHub));

    public ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromException<ForgePullRequestStatus>(new ForgeUnavailableException(Forge.GitHub));

    public ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromException<ForgeMergeResult>(new ForgeUnavailableException(Forge.GitHub));

    public ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        ValueTask.FromException<bool>(new ForgeUnavailableException(Forge.GitHub));
}
