using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkRepositoryIdentitiesGateway"/> (EP-007), forge-neutral: the SDK repository the administrator gave for
/// the API and the language, known by what the <see cref="ISdkContractForge"/> of its forge says of it now; a repository of a
/// forge Foundry does not start the CI of is known by nothing.
/// </summary>
internal sealed class ForgeSdkRepositoryIdentities(ISdkRepositoriesGateway repositories, IReadOnlyDictionary<Forge, ISdkContractForge> forges) : ISdkRepositoryIdentitiesGateway
{
    public async Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken) =>
        (await repositories.ReadAsync(cancellationToken).ConfigureAwait(false)).Serving(target) is { } given && forges.GetValueOrDefault(given.Repository.Forge) is { } forge
            ? await forge.IdentityOfAsync(given.Repository, cancellationToken).ConfigureAwait(false)
            : null;
}
