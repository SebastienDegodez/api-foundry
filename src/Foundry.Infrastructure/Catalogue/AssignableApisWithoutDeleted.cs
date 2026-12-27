using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The APIs an administrator may assign (A2.9): one deleted now is named nowhere among the assignments, its decisions included, and its
/// assignment, which gives it back its team once it is restored, is not withdrawn meanwhile.
/// </summary>
internal sealed class AssignableApisWithoutDeleted(IAssignableApis apis, IDeletedApis deletions) : IAssignableApis
{
    public async Task<AssignableApis> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var known = await apis.ReadAsync(teams, cancellationToken);
        return known with { Hidden = known.Hidden.Union(await deletions.DeletedAsync(cancellationToken)).ToHashSet() };
    }

    public Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken) => apis.PartnersOfAsync(api, cancellationToken);
}
