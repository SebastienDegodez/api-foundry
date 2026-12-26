using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The access of the partner companies to the APIs that a decision of Team context would end (A4.2). In <c>Shared</c>, as
/// <see cref="IAssignableApis"/>, and served by the Catalogue, for the same reason.
/// </summary>
public interface IPartnerAccess
{
    /// <summary>What the partner companies read now, which tells the losses of any decision; no loss before the first pass.</summary>
    Task<PartnerLosses> ReadAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The APIs open to a partner company that would have no owner any more if <paramref name="ownerOf"/> told the owner of a repository
/// and <paramref name="assigned"/> the assignments, by name, with the companies that read them. Neither one without owner already nor one
/// private to its team, which no partner reads: a private API is never named here. It reads nothing itself: it may be asked under the
/// lock of a journal, from what is held at that very moment.
/// </summary>
public delegate IReadOnlyList<LostPartnerAccess> PartnerLosses(Func<RepositoryName, ApiOwner> ownerOf, AssignedApis assigned);
