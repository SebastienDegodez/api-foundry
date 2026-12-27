using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: what Foundry and Microcks hold for an API beside its contract, as the last pass of the catalogue kept it.</summary>
public interface IApisInUse
{
    /// <summary>What they hold for this API; none without an OpenAPI contract, and while a part of it was not read.</summary>
    Task<ApiInUse?> OfAsync(ApiName api, CancellationToken cancellationToken);
}
