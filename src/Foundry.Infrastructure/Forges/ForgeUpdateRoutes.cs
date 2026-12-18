using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>The rewrites of pull requests, by the forge of the repository of each delivery; a forge without one is unavailable (FR-302, Q2).</summary>
internal sealed class ForgeUpdateRoutes(IReadOnlyDictionary<Forge, IForgePullRequestUpdates> updates) : IForgePullRequestUpdates
{
    private readonly Dictionary<Forge, IForgePullRequestUpdates> updates = new(updates);

    public async ValueTask<Uri?> UpdateAsync(PullRequestDelivery delivery, CancellationToken cancellationToken)
    {
        var forge = delivery.Base().Repository.Forge;
        return await (updates.GetValueOrDefault(forge) ?? throw new ForgeUnavailableException(forge)).UpdateAsync(delivery, cancellationToken).ConfigureAwait(false);
    }
}
