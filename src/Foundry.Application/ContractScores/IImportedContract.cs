using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: the contract of an API as it is imported now, without waiting for the next pass of the catalogue.</summary>
public interface IImportedContract
{
    /// <summary>The OpenAPI contract imported last for this API; none when it has none, and when nobody can tell in time.</summary>
    Task<ScorableContract?> OfAsync(ApiName api, CancellationToken cancellationToken);
}
