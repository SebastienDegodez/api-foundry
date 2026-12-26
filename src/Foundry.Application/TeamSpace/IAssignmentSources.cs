using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: what the assignment of an API reads beside its journal (A4.1): the team spaces and their repositories, the APIs of the
/// catalogue and the partner companies they are open to. Read-only: the use cases and the domain decide.
/// </summary>
public interface IAssignmentSources
{
    /// <summary>Whether Foundry knows this team space.</summary>
    Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken);

    /// <summary>The APIs an administrator of these teams may assign, and those they must not be told of.</summary>
    Task<AssignableApis> ApisAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>The companies this API is open to at this very moment, by name.</summary>
    Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>
    /// What the repositories of the team spaces tell of their owners at this very moment, never the assignments: it is asked while one is
    /// being recorded. Fails with <see cref="TeamRepositoriesUnreadableException"/> when their journal cannot be read.
    /// </summary>
    Task<RepositoryOwners> RepositoryOwnersAsync(CancellationToken cancellationToken);
}
