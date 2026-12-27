using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contributions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: what Foundry and Microcks hold for an API beside its contract, as the passes of the catalogue kept it and as its owner and its SDK are now.</summary>
public interface IApisInUse
{
    /// <summary>What they hold for this API; none without an OpenAPI contract, and while a part of it was not read.</summary>
    Task<ApiInUse?> OfAsync(ApiName api, CancellationToken cancellationToken);
}
