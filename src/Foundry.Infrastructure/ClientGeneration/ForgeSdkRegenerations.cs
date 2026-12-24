using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="ISdkRegenerationsGateway"/> (EP-007), forge-neutral:
/// a repository is reached by the <see cref="ISdkContractForge"/> of its forge; one of a forge Foundry does not start the CI of
/// is refused (<see cref="SdkRepositoryForgeNotServedException"/>).
/// </summary>
internal sealed class ForgeSdkRegenerations(IReadOnlyDictionary<Forge, ISdkContractForge> forges) : ISdkRegenerationsGateway
{
    public Task RequestAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var forge = repository.Repository.Forge;
        return (forges.GetValueOrDefault(forge) ?? throw new SdkRepositoryForgeNotServedException(forge)).StartAsync(repository, contract, cancellationToken);
    }
}
