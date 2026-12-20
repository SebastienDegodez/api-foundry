using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: reads the SDK repositories the administrators gave to Foundry (EP-007), in the files of the instance or its database.
/// The queries hold it alone; the command that gives a repository holds <see cref="ISdkRepositoryWriterGateway"/>.
/// </summary>
public interface ISdkRepositoriesGateway
{
    Task<SdkRepositories> ReadAsync(CancellationToken cancellationToken);
}
