using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The port <see cref="ISdkApiSightingsGateway"/> of the SDK repositories answered by the catalogue's published query
/// <see cref="ISeenApis"/> (A5.2), an API private to other teams not being seen, and <see cref="IContractsInForce"/> for the
/// version in force, still while Microcks serves a version only proposed.
/// </summary>
internal sealed class CatalogueSdkApiSightings(ISeenApis seen, IContractsInForce contracts) : ISdkApiSightingsGateway
{
    public Task<bool> SeesAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) =>
        seen.SeesAsync(api, teams, cancellationToken);

    public Task<ApiVersion?> VersionInForceAsync(ApiName api, CancellationToken cancellationToken) => contracts.LastVersionOfAsync(api, cancellationToken);
}
