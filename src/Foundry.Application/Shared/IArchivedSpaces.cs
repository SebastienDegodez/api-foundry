using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The one rule « is this team space archived » (A2.2), asked wherever the spaces, or what they hold, are read, never once per view. In
/// <c>Shared</c>, as <see cref="IDeletedApis"/>, and served by Access: Team context, the Catalogue, Traffic and the entry point ask for it.
/// </summary>
public interface IArchivedSpaces
{
    /// <summary>
    /// The spaces archived now, read again on every call. Fails with <see cref="ArchivedSpacesUnreadableException"/> while their journal
    /// cannot be read: an archived space is never taken for an open one for want of an answer.
    /// </summary>
    Task<ArchivedSpaces> ReadAsync(CancellationToken cancellationToken);
}
