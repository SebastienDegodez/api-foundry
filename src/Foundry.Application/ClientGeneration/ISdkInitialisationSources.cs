using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port of <see cref="InitialiseSdkRepositoryUseCase"/> (EP-007), read only: the owner team of the API, the languages the instance offers, its contract in force
/// as the catalogue serves it to that team, whose only server is the mock of the API, the Kiota Foundry pins (FR-401) and the
/// version of the Kiota the instance runs (Q1).
/// </summary>
public interface ISdkInitialisationSources : ISdkInitialisationOffer
{
    Task<SdkContract> ContractOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    PinnedGenerator Generator();

    /// <summary>The version of the Kiota the instance runs; none when it runs none.</summary>
    Task<GeneratorVersion?> InstalledAsync(CancellationToken cancellationToken);
}
