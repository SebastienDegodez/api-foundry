using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repositories as the forge knows them (<paramref name="identities"/>), but one whose pipeline was revoked (EP-007): it is
/// <see cref="SdkPipelineRevokedException"/> before its forge is asked. While nobody can tell what is revoked, none is known.
/// </summary>
internal sealed class SdkRepositoriesNotRevoked(
    ISdkRepositoryIdentitiesGateway identities, ISdkRepositoriesGateway repositories, ISdkPipelineRevocations revocations) : ISdkRepositoryIdentitiesGateway
{
    public async Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken)
    {
        var given = (await repositories.ReadAsync(cancellationToken).ConfigureAwait(false)).Serving(target);
        return given is not null && await revocations.IsRevokedAsync(given, cancellationToken).ConfigureAwait(false)
            ? throw new SdkPipelineRevokedException()
            : await identities.ServingAsync(target, cancellationToken).ConfigureAwait(false);
    }
}
