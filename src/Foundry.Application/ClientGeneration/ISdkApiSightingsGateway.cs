using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port of <see cref="ReadApiSdkRepositoriesUseCase"/> (EP-007, A5.2): whether a person of these teams sees the API in the
/// catalogue; an API private to teams of which they are none has no SDK repository for them, as one that does not exist; and the
/// version of the contract in force, which the code of an SDK is compared to.
/// </summary>
public interface ISdkApiSightingsGateway
{
    Task<bool> SeesAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>The version in force; none for an API whose contract or version is only proposed, or that no team owns.</summary>
    Task<ApiVersion?> VersionInForceAsync(ApiName api, CancellationToken cancellationToken);
}
