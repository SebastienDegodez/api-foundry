using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// The gateways that read and merge a pull request Foundry opened, one per forge, behind the forge-neutral port (E4.3): a
/// pull request is read and merged by the gateway of its base repository's forge; a forge without a gateway is unavailable.
/// </summary>
public sealed class ForgeMergeRoutes(IReadOnlyDictionary<Forge, IPullRequestMergesGateway> merges) : IPullRequestMergesGateway
{
    private readonly Dictionary<Forge, IPullRequestMergesGateway> merges = new(merges);

    public ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest) => Gateway(pullRequest).StatusOf(pullRequest);

    public ForgeMergeResult Merge(PullRequestLocation pullRequest) => Gateway(pullRequest).Merge(pullRequest);

    public async ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await Gateway(pullRequest).StatusOfAsync(pullRequest, cancellationToken).ConfigureAwait(false);

    public async ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await Gateway(pullRequest).MergeAsync(pullRequest, cancellationToken).ConfigureAwait(false);

    private IPullRequestMergesGateway Gateway(PullRequestLocation pullRequest)
    {
        var forge = pullRequest.Branches.Base.Repository.Forge;
        return merges.GetValueOrDefault(forge) ?? throw new ForgeUnavailableException(forge);
    }
}
