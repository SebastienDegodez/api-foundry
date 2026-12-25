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

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL); refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken);

    /// <summary>The owner of a repository.</summary>
    ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The APIs an administrator assigned, which tell the owner of a contract read in a repository before the repository does (A4.1).</summary>
    ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken);
}
