using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The transitions a team declares in <c>.foundry/dictionaries/transitions.yaml</c> (E3.5, §14), within the bounds of a
/// hostile file: 200 entries, 100 characters a text; an entry over them, missing a part or going nowhere is skipped alone.
/// Port of RetrieveTeamTransitionsTest.java.
/// </summary>
public sealed class RetrieveTeamTransitionsTests
{
    private static readonly TeamSpaceId Team = new("orders-team");

    [Fact]
    public void EachEntryIsReadTrimmedInFileOrder() =>
        Assert.Equal(
            [new TeamTransitions.TeamTransitionView("status", "PENDING", "PAID"), new TeamTransitions.TeamTransitionView("status", "PENDING", "CANCELLED")],
            Read([new(" status ", " PENDING ", " PAID "), new("status", "PENDING", "CANCELLED")]));

    [Fact]
    public void AnEntryMissingAPartOverTheBoundsOrGoingNowhereIsSkippedAlone()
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

        Assert.Equal([new TeamTransitions.TeamTransitionView(longest, longest, "B")], Read(transitions));
    }

    [Fact]
    public void AtMostTwoHundredEntriesAreReadTheSkippedOnesNotCounted()
    {
        List<ITeamTransitionFilesGateway.DeclaredTransition> transitions =
        [
            new(string.Empty, "A", "B"),
            .. Enumerable.Range(0, 201).Select(index => new ITeamTransitionFilesGateway.DeclaredTransition("status", "A", "S" + index)),
        ];

        var read = Read(transitions);

        Assert.Equal(200, read.Count);
        Assert.Equal("S199", read[^1].To);
    }

    private static List<TeamTransitions.TeamTransitionView> Read(List<ITeamTransitionFilesGateway.DeclaredTransition> transitions) =>
        [.. new RetrieveTeamTransitionsUseCase(new Files(transitions)).Retrieve(new RetrieveTeamTransitionsQuery(Team)).Transitions];

    private sealed class Files(List<ITeamTransitionFilesGateway.DeclaredTransition> transitions) : ITeamTransitionFilesGateway
    {
        public IReadOnlyList<ITeamTransitionFilesGateway.DeclaredTransition> Transitions(TeamSpaceId teamSpaceId) => transitions;
    }
}
