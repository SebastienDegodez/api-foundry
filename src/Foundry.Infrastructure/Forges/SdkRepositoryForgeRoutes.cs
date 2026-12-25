using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// The readers of SDK repositories, one per forge, behind the forge-neutral port (EP-007): a repository is read by the reader
/// of its forge. A forge without one (no GitHub App configured, or a forge Foundry does not read SDK repositories on yet) is
/// <see cref="SdkRepositoryForgeNotServedException"/>.
/// </summary>
internal sealed class SdkRepositoryForgeRoutes(IReadOnlyDictionary<Forge, ISdkRepositoryForgesGateway> readers) : ISdkRepositoryForgesGateway
{
    public Task<RepositoryName?> NameOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ReaderOf(repository).NameOfAsync(repository, cancellationToken);

    public Task<ForgeRights?> RightsOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ReaderOf(repository).RightsOnAsync(repository, cancellationToken);

    public Task<RepositoryRoot> RootOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ReaderOf(repository).RootOfAsync(repository, cancellationToken);

    private ISdkRepositoryForgesGateway ReaderOf(RepositoryName repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        return readers.GetValueOrDefault(repository.Forge) ?? throw new SdkRepositoryForgeNotServedException(repository.Forge);
    }
}
