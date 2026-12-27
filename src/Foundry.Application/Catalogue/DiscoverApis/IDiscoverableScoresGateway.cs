using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="DiscoverApisUseCase"/>: the status of the contracts, as the Foundry instance serves it to the person. It
/// only completes the list: an instance that does not give it, refuses it or is slow to answer gives none, never a failure.
/// </summary>
public interface IDiscoverableScoresGateway
{
    /// <summary>The status of the contract of each API that has one the person may read.</summary>
    Task<IReadOnlyDictionary<ApiName, DiscoveredScoreViewModel>> ServedAsync(CancellationToken cancellationToken);
}
