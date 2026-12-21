using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: keeps an SDK repository an administrator gave to Foundry (EP-007). A gift is kept once; the store decides again,
/// under its lock or by its constraints, on what it holds when it records it (<see cref="SdkRepositories.Admits"/>), so that
/// two administrators never both give one repository.
/// </summary>
public interface ISdkRepositoryWriterGateway : ISdkRepositoriesGateway
{
    Task RecordAsync(SdkRepositoryId id, SdkRepository repository, CancellationToken cancellationToken);
}
