using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repositories as the forge knows them (<paramref name="identities"/>), none for an API no team owns (A4.2): the CI of its SDK
/// then reads its contract no more than a person does, until a team owns it again.
/// </summary>
internal sealed class SdkRepositoriesOfOwnedApis(ISdkRepositoryIdentitiesGateway identities, IUnownedApis unowned) : ISdkRepositoryIdentitiesGateway
{
    public async Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken)
    {
        var without = await unowned.UnownedAsync(cancellationToken).ConfigureAwait(false);
        return without.Contains(target.Api) ? null : await identities.ServingAsync(target, cancellationToken).ConfigureAwait(false);
    }
}
