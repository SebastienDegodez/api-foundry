using Foundry.Application.ClientGeneration;
using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The SDK repositories the Administration lists (EP-007), but those of the APIs deleted from the catalogue now (A2.9): the list names no such
/// API, and what <paramref name="repositories"/> keeps stays whole, so that a repository is there again once its API is restored, and is still
/// refused to another API meanwhile.
/// </summary>
internal sealed class SdkRepositoriesWithoutDeleted(ISdkRepositoriesGateway repositories, IDeletedApis deletions) : ISdkRepositoriesGateway
{
    public async Task<SdkRepositories> ReadAsync(CancellationToken cancellationToken)
    {
        var deleted = await deletions.DeletedAsync(cancellationToken).ConfigureAwait(false);
        return (await repositories.ReadAsync(cancellationToken).ConfigureAwait(false)).Except(deleted);
    }
}
