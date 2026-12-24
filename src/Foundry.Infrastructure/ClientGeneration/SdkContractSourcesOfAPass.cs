using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkContractSources"/> (EP-007), one per pass: it forwards to the three ports it is made of, and bounds
/// what the pass costs. A commit is looked for only when no recent search of that version stands (<see cref="SdkContractSearches"/>),
/// and for <paramref name="most"/> APIs at most, those that fail counted. A search that fails is not remembered: the next pass
/// makes it again.
/// </summary>
internal sealed class SdkContractSourcesOfAPass(
    ISdkContractsInForce contracts, ISdkContractOriginsGateway origins, ISdkRepositoryIdentitiesGateway identities, SdkContractSearches searches, int most = SdkContractSourcesOfAPass.Most)
    : ISdkContractSources
{
    /// <summary>The commits a pass looks for: a search is some 33 requests to GitHub (11 reads, each with its token), a pass then some 330.</summary>
    internal const int Most = 10;

    private int made;

    public Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken) => contracts.VersionOfAsync(api, cancellationToken);

    public async Task<ContractOrigin?> OriginOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (searches.Of(api) is { } standing)
        {
            return standing.Origin;
        }

        if (made >= most)
        {
            return null;
        }

        made++;
        var origin = await origins.OriginOfAsync(api, cancellationToken).ConfigureAwait(false);
        searches.Keep(api, origin);
        return origin;
    }

    public Task<SdkRepositoryIdentity?> IdentityOfAsync(SdkTarget target, CancellationToken cancellationToken) => identities.ServingAsync(target, cancellationToken);
}
