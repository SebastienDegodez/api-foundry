using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The transitions a team declares in <c>.foundry/dictionaries/transitions.yaml</c> (E3.5, §14), within the bounds of a
/// hostile file: 200 entries, 100 characters a text; an entry over them, missing a part or going nowhere is skipped alone.
/// </summary>
public sealed class TeamSpaceTransitionsTests
{
    private static readonly TeamSpaceId Team = new("orders-team");

    [Fact]
    public async Task AnEntryMissingAPartOverTheBoundsOrGoingNowhereIsSkippedAlone()
    {
        var longest = new string('x', 100);
        List<ITeamTransitionFilesGateway.DeclaredTransition> transitions =
        [
            new(null, "A", "B"),
            new("status", null, "B"),
            new("status", "A", null),
            new(" ", "A", "B"),
            new("status", string.Empty, "B"),
            new("status", "A", " "),
            new(longest + "x", "A", "B"),
            new("status", longest + "x", "B"),
            new("status", "A", longest + "x"),
            new("status", "A", " A "),
            new(longest, longest, "B"),
        ];

        Assert.Equal([new TeamTransitions.TeamTransitionView(longest, longest, "B")], await Read(transitions));
    }

    [Fact]
    public async Task AtMostTwoHundredEntriesAreReadTheSkippedOnesNotCounted()
    {
        List<ITeamTransitionFilesGateway.DeclaredTransition> transitions =
        [
            new(string.Empty, "A", "B"),
            .. Enumerable.Range(0, 201).Select(index => new ITeamTransitionFilesGateway.DeclaredTransition("status", "A", "S" + index)),
        ];

        var read = await Read(transitions);

        Assert.Equal(200, read.Count);
        Assert.Equal("S199", read[^1].To);
    }

    private static async Task<List<TeamTransitions.TeamTransitionView>> Read(List<ITeamTransitionFilesGateway.DeclaredTransition> transitions) =>
        [.. (await new TeamSpaceTransitions(new Files(transitions)).TransitionsAsync(Team, TestContext.Current.CancellationToken)).Transitions];

    private sealed class Files(List<ITeamTransitionFilesGateway.DeclaredTransition> transitions) : ITeamTransitionFilesGateway
    {
        public ValueTask<IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition>> TransitionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition>>(transitions);
    }
}
