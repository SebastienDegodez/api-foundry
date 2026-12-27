using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>Adapter of <see cref="IApisInUse"/>: the numbers the catalogue publishes of an API (<see cref="IApiCoverages"/>), as what its contribution judges.</summary>
internal sealed class CatalogueApisInUse(IApiCoverages coverages) : IApisInUse
{
    public async Task<ApiInUse?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        await coverages.OfAsync(api, cancellationToken) is { } coverage
            ? new ApiInUse(new ExemplifiedOperations(new Share(coverage.Mocked, coverage.Operations), new Share(coverage.Reviewed, coverage.Operations)), coverage.Owned)
            : null;
}
