using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// The gateways that read, merge and close a pull request Foundry opened, one per forge, behind the forge-neutral port (E4.3): a
/// pull request is read, merged and closed by the gateway of its base repository's forge; a forge without a gateway is unavailable.
/// </summary>
internal sealed class ForgeMergeRoutes(IReadOnlyDictionary<Forge, IPullRequestMergesGateway> merges) : IPullRequestMergesGateway
{
    private readonly Dictionary<Forge, IPullRequestMergesGateway> merges = new(merges);

    public async ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await Gateway(pullRequest).StatusOfAsync(pullRequest, cancellationToken).ConfigureAwait(false);

    public async ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await Gateway(pullRequest).MergeAsync(pullRequest, cancellationToken).ConfigureAwait(false);

    public async ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken) =>
        await Gateway(pullRequest).CloseAsync(pullRequest, cancellationToken).ConfigureAwait(false);

    private IPullRequestMergesGateway Gateway(PullRequestLocation pullRequest)
    {
        var forge = pullRequest.Branches.Base.Repository.Forge;
        return merges.GetValueOrDefault(forge) ?? throw new ForgeUnavailableException(forge);
    }
}
