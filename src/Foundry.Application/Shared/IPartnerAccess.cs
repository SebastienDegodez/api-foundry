using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The access of the partner companies to the APIs that a decision of Team context would end (A4.2). In <c>Shared</c>, as
/// <see cref="IAssignableApis"/>, and served by the Catalogue, for the same reason.
/// </summary>
public interface IPartnerAccess
{
    /// <summary>
    /// The APIs open to a partner company that would have no owner any more if <paramref name="ownerOf"/> told the owner of a repository
    /// and <paramref name="assigned"/> the assignments, by name, with the companies that read them now. Neither one without owner already
    /// nor one private to its team, which no partner reads: a private API is never named here. None before the first pass.
    /// </summary>
    Task<IReadOnlyList<LostPartnerAccess>> LostUnderAsync(Func<RepositoryName, ApiOwner> ownerOf, AssignedApis assigned, CancellationToken cancellationToken);
}
