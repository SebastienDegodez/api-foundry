using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The links a team declares in <c>.foundry/dictionaries/links.yaml</c> (E3.4), within the bounds of a hostile file: 200
/// entries, 20 parameters an entry, 300 characters a text; an entry over them or missing a part is skipped alone.
/// </summary>
public sealed class TeamSpaceLinksTests
{
    private static readonly TeamSpaceId Team = new("payments-team");

    [Fact]
    public async Task AnEntryMissingAPartOrOverTheBoundsIsSkippedAlone()
    {
        var longest = new string('x', 300);
        List<ITeamLinkFilesGateway.DeclaredLink> links =
        [
            Link("POST /a", "GET /b", "p", "$response.body#/p"),
            Link(string.Empty, "GET /b", "p", "e"),
            Link("POST /a", " ", "p", "e"),
            Link(null, "GET /b", "p", "e"),
            Link("POST /a", null, "p", "e"),
            new("POST /a", "GET /b", null),
            new("POST /a", "GET /b", new OrderedDictionary<string, string?>()),
            Link("POST /a", "GET /b", string.Empty, "e"),
            Link("POST /a", "GET /b", "p", null),
            Link(longest + "x", "GET /b", "p", "e"),
            Link("POST /a", longest + "x", "p", "e"),
            Link("POST /a", "GET /b", longest + "x", "e"),
            Link("POST /a", "GET /b", "p", longest + "x"),
            Link(longest, longest, longest, longest),
            new("POST /a", "GET /b", Parameters(20)),
            new("POST /a", "GET /b", Parameters(21)),
        ];

        Assert.Equal(
            ["POST /a 1", longest + " 1", "POST /a 20"],
            (await Read(links)).Select(link => link.Operation + " " + link.Parameters.Count).ToList());
    }

    private static async Task<List<TeamLinks.TeamLinkView>> Read(List<ITeamLinkFilesGateway.DeclaredLink> links) =>
        [.. (await new TeamSpaceLinks(new Files(links)).LinksAsync(Team, TestContext.Current.CancellationToken)).Links];

    private static ITeamLinkFilesGateway.DeclaredLink Link(string? operation, string? target, params string?[] parameters)
    {
        var written = new OrderedDictionary<string, string?>();
        for (var at = 0; at < parameters.Length; at += 2)
        {
            written[parameters[at]!] = parameters[at + 1];
        }

        return new ITeamLinkFilesGateway.DeclaredLink(operation, target, written);
    }

    private static OrderedDictionary<string, string?> Parameters(int count)
    {
        var written = new OrderedDictionary<string, string?>();
        foreach (var index in Enumerable.Range(0, count))
        {
            written["p" + index] = "$response.body#/p" + index;
        }

        return written;
    }

    private sealed class Files(List<ITeamLinkFilesGateway.DeclaredLink> links) : ITeamLinkFilesGateway
    {
        public ValueTask<IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink>> LinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ITeamLinkFilesGateway.DeclaredLink>>(teamSpaceId == Team ? links : []);
    }
}
