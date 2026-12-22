using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: opens, as Foundry's application, the pull request of the initialisation of an SDK repository (EP-007), titled and
/// described in the pull request language of the owner team, its files with the manifest that says who owns what. A forge that
/// cannot be reached is <see cref="SdkRepositoryForgeUnavailableException"/>; a forge Foundry does not serve SDK repositories
/// on, <see cref="SdkRepositoryForgeNotServedException"/>.
/// </summary>
public interface ISdkInitialisationsGateway : ISdkRepositoryStatesGateway
{
    Task OpenAsync(SdkInitialisationId id, SdkInitialisation initialisation, TeamSpaceId owner, CancellationToken cancellationToken);
}
