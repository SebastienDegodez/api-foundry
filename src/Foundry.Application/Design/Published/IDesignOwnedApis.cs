using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design: the APIs Microcks holds with their owner (API ownership rule, §11 Isolation),
/// as plain records, and the owner of a repository. Implemented by <see cref="OwnedApisOfDesign"/>.
/// </summary>
public interface IDesignOwnedApis
{
    /// <summary>Every REST API imported into Microcks; refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken);

    /// <summary>Every API the catalogue lists (REST, Events, GraphQL and gRPC); refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken);

    /// <summary>The owner of a repository.</summary>
    ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken);
}
