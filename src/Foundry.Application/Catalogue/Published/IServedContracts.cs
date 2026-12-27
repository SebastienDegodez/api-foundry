using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue.Published;

/// <summary>
/// Published query interface of the catalogue: the OpenAPI contract Microcks serves now for an API, asked of Microcks without
/// waiting for the next pass. Implemented by <c>ServedContracts</c> of the catalogue.
/// </summary>
public interface IServedContracts
{
    /// <summary>
    /// The contract of the most recent version Microcks holds of this API, the one the next pass would show; none for an API
    /// without an OpenAPI contract, and when Microcks does not answer.
    /// </summary>
    Task<ServedContract?> OfAsync(ApiName api, CancellationToken cancellationToken);
}

/// <summary>The text of the contract Microcks serves for this version of an API, and the team spaces that own this version.</summary>
public sealed record ServedContract(ApiIdentity Api, string Text, IReadOnlyList<TeamSpaceId> Owners);
