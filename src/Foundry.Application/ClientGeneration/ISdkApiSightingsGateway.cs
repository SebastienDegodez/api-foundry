using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port of <see cref="ReadApiSdkRepositoriesUseCase"/> (EP-007, A5.2): whether a person of these teams sees the API in the
/// catalogue; an API private to teams of which they are none has no SDK repository for them, as one that does not exist.
/// </summary>
public interface ISdkApiSightingsGateway
{
    Task<bool> SeesAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
