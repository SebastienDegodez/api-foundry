using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkRepositoryIdentitiesGateway"/> (EP-007), forge-neutral: the SDK repository the administrator gave for
/// the API and the language, known by what the <see cref="ISdkContractForge"/> of its forge says of it now; a repository of a
/// forge Foundry does not start the CI of is known by nothing. One whose pipeline was revoked is refused before its forge is asked.
/// </summary>
internal sealed class ForgeSdkRepositoryIdentities(
    ISdkRepositoriesGateway repositories, IReadOnlyDictionary<Forge, ISdkContractForge> forges, ISdkPipelineRevocations revocations) : ISdkRepositoryIdentitiesGateway
{
    public async Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken)
    {
        if ((await repositories.ReadAsync(cancellationToken).ConfigureAwait(false)).Serving(target) is not { } given || forges.GetValueOrDefault(given.Repository.Forge) is not { } forge)
        {
            return null;
        }

        return await revocations.IsRevokedAsync(given, cancellationToken).ConfigureAwait(false)
            ? throw new SdkPipelineRevokedException(target.Api)
            : await forge.IdentityOfAsync(given.Repository, cancellationToken).ConfigureAwait(false);
    }
}
