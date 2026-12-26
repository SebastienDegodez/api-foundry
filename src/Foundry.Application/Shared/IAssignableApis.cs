using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// The APIs an administrator of the instance may assign to a team space (A4.1), and the partner companies whose access follows them
/// (A4.3). In <c>Shared</c>, as <see cref="IKnownTeamSpaces"/>, and served by the Catalogue: Team context asks for it and the Catalogue
/// already reads Team context, so a query published by the Catalogue would close a loop between the two.
/// </summary>
public interface IAssignableApis
{
    /// <summary>
    /// The APIs with a contract the catalogue holds, by name, that an administrator of these teams may be told of: a private API of a
    /// team they are not in is only counted among the hidden ones, while one that no team owns is told, since nobody else could give
    /// it one. A private API the catalogue holds no more is named apart, since its team cannot be told here. None before the first pass.
    /// </summary>
    Task<AssignableApis> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>
    /// The companies this API is open to now, by name, whatever became of it in the catalogue. Reads only what was decided about the
    /// partners, never who owns an API: it is asked while an assignment is being recorded.
    /// </summary>
    Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken);
}

/// <summary>
/// The APIs an administrator may assign, the names of those they must not be told of, and those of the private APIs the catalogue holds no
/// more, <paramref name="Gone"/>: whether they may be told of one depends on the space it is assigned to. <paramref name="Lost"/> tells
/// those the partners would no longer read, their assignment withdrawn.
/// </summary>
public sealed record AssignableApis(IReadOnlyList<AssignableApi> Apis, IReadOnlySet<ApiName> Hidden, IReadOnlySet<ApiName> Gone, LostOnceWithdrawn Lost);

/// <summary>
/// The APIs that no partner company would read any more, for want of an owner, once the assignment of each is withdrawn (A4.2), if
/// <paramref name="ownerOf"/> told the owner of a repository. Never a private one, which no partner reads already. It reads nothing itself:
/// it may be asked while an assignment is being recorded.
/// </summary>
public delegate IReadOnlySet<ApiName> LostOnceWithdrawn(Func<RepositoryName, ApiOwner> ownerOf);

/// <summary>An API with a contract, who owns it now, and the companies it is open to.</summary>
public sealed record AssignableApi(ApiIdentity Api, ApiOwner Owner, IReadOnlyList<NamedPartner> Partners);
