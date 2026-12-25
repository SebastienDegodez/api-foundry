using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApiAssignments;

/// <summary>The APIs assigned to a team space (A4.1), as a test says; none for the scenarios that assign none.</summary>
internal sealed class Assigned : ITeamSpaceAssignments
{
    private readonly Dictionary<ApiName, TeamSpaceId> spaces = [];

    /// <summary>No API assigned, for the tests that never assign one.</summary>
    internal static ITeamSpaceAssignments Nothing { get; } = new Assigned();

    public void Give(string api, string space) => spaces[new ApiName(api)] = new TeamSpaceId(space);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => new(new AssignedApis(spaces));
}
