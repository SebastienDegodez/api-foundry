using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores.Contributions;

/// <summary>
/// Adapter of <see cref="IApisInUse"/>: the numbers the catalogue publishes of an API (<see cref="IApiCoverages"/>) and the SDK the client
/// generation knows of it (<see cref="ISdkLinks"/>), as what its contribution judges; none while either cannot tell.
/// </summary>
internal sealed class CatalogueApisInUse(IApiCoverages coverages, ISdkLinks sdks) : IApisInUse
{
    public async Task<ApiInUse?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        await coverages.OfAsync(api, cancellationToken) is { } coverage && await sdks.HasSdkAsync(api, cancellationToken) is { } hasSdk
            ? new ApiInUse(ContractOf(coverage), new ApiTies(coverage.Owned, hasSdk))
            : null;

    private static ContractInUse ContractOf(ApiCoverage coverage) => new(
        new ExemplifiedOperations(new Share(coverage.Mocked, coverage.Operations), new Share(coverage.Reviewed, coverage.Operations)),
        new FollowedContract(new ComparedTraffic(coverage.ComparedAt, coverage.Settled), ChangesOf(coverage.ChangesTold)));

    /// <summary>The change since the version before, told or not; without one to tell, nothing to judge.</summary>
    private static Share ChangesOf(bool? told) => told is { } one ? new Share(one ? 1 : 0, 1) : new Share(0, 0);
}
