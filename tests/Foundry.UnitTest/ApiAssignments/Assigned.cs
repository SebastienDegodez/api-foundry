using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ApiAssignments;

/// <summary>What the team spaces hold, as the instance tells it: these repositories, none by default, and the APIs a test assigns (A4.1).</summary>
internal sealed class Assigned(IInstanceBindings? repositories = null) : IInstanceBindings
{
    private readonly Dictionary<ApiName, TeamSpaceId> spaces = [];

    public void Give(string api, string space) => spaces[new ApiName(api)] = new TeamSpaceId(space);

    public async ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) =>
        (repositories is null ? RepositoryOwners.None() : await repositories.OwnersAsync(cancellationToken)).Assigning(new AssignedApis(spaces));
}
