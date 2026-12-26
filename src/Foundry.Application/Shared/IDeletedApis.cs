using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The one rule « is this API deleted from the catalogue of Foundry » (A2.9), asked wherever something of an API is read, never once per
/// view. In <c>Shared</c>, as <see cref="IAssignableApis"/>, and served by the Catalogue, for the same reason: Team context and Test design
/// ask for it and the Catalogue already reads them.
/// </summary>
public interface IDeletedApis
{
    /// <summary>
    /// The names of the APIs deleted now, read again on every call; whatever Microcks holds or imports under one of them, Foundry shows
    /// nothing of it. Fails while the journal of the deletions cannot be read: a deleted API is never shown for want of an answer.
    /// </summary>
    Task<IReadOnlySet<ApiName>> DeletedAsync(CancellationToken cancellationToken);
}
