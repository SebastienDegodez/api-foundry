using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// Zones 4 and 5 of the Context screen through the host (EP-014-S02, E4.1, E4.2, E5.5): the team memory and its discards
/// (<c>/api/team-memory</c>), the skills of the team space (<c>GET /api/skills</c>) and the validation of a value typed in the
/// example editor (<c>POST /api/proposals/{id}/items/validation</c>). The skill files are read from disk, on a team spaces
/// directory of their own (<see cref="TeamSpaceSkillsHost"/>). The memory journal has no adapter yet: on the real host the
/// memory remembers nothing and a discard answers 501; its happy paths run on doubles. The validation's verdicts are tested
/// with the review routes (<see cref="ProposalReviewApiTest"/>).
/// </summary>
public sealed class TeamSpaceMemoryApiTest(TeamSpaceHost host, TeamSpaceDoublesHost doubles, TeamSpaceSkillsHost skillFiles)
    : IClassFixture<TeamSpaceHost>, IClassFixture<TeamSpaceDoublesHost>, IClassFixture<TeamSpaceSkillsHost>
{
    private const string Claire = "payments-qa-team";

    [Fact]
    public async Task The_memory_lists_its_promoted_files_and_proposes_nothing_it_never_recorded()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/team-memory", Claire);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"proposed":[],"promoted":[{"file":"customers.yaml","field":"customer.id","values":1}],"threshold":3}""", await response.TextAsync());
    }

    [Fact]
    public async Task A_value_the_memory_proposes_is_discarded_for_good_and_never_proposed_again()
    {
        doubles.Memory.Confirm(Claire, "order.status", "SHIPPED", "proposal-1", "proposal-2", "proposal-3");
        using var before = await doubles.SendAsync(HttpMethod.Get, "/api/team-memory", Claire);
        using var discarded = await doubles.SendAsync(HttpMethod.Post, "/api/team-memory/discard", Claire, new { field = "order.status", value = "SHIPPED" });
        using var again = await doubles.SendAsync(HttpMethod.Post, "/api/team-memory/discard", Claire, new { field = "order.status", value = "SHIPPED" });

        Assert.Equal("""[{"field":"order.status","value":"SHIPPED","confirmations":3}]""", (await before.JsonAsync()).GetProperty("proposed").GetRawText());
        Assert.Equal(HttpStatusCode.OK, discarded.StatusCode);
        Assert.Equal(0, (await discarded.JsonAsync()).GetProperty("proposed").GetArrayLength());
        await again.AssertRefusedAsync(HttpStatusCode.NotFound, "LearnedValueNotFound");
    }

    [Fact]
    public async Task A_body_that_names_no_proposed_value_is_not_found_never_a_server_error()
    {
        using var unknown = await host.SendAsync(HttpMethod.Post, "/api/team-memory/discard", Claire, new { field = "customer.id", value = "CUS-99999" });
        using var empty = await host.SendAsync(HttpMethod.Post, "/api/team-memory/discard", Claire, "{}");

        await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "LearnedValueNotFound");
        await empty.AssertRefusedAsync(HttpStatusCode.NotFound, "LearnedValueNotFound");
    }

    [Fact]
    public async Task A_team_space_whose_folders_hold_no_skill_lists_none_on_the_real_host()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/skills", Claire);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"skills":[],"refused":[]}""", await response.TextAsync());
    }

    [Fact]
    public async Task The_company_and_team_skill_files_are_read_from_disk_with_their_commit_and_the_malformed_one_refused()
    {
        using var response = await skillFiles.SendAsync(HttpMethod.Get, "/api/skills", Claire);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """{"skills":[{"name":"acme-contract-numbers","from":"company","kind":"skill","file":".foundry/skills/acme-contract-numbers/SKILL.md","description":"Contract numbers in the house format","commit":null},"""
            + """{"name":"payments-iban-rules","from":"team","kind":"skill","file":".foundry/skills/payments-iban-rules/SKILL.md","description":"Payment references of the payments team","commit":"a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4"},"""
            + """{"name":"reviewer","from":"team","kind":"agent","file":".foundry/skills/reviewer.agent.md","description":"Reviews values before they are proposed","commit":"a41f9c2e0d4b4a1c9f8e7d6c5b4a39281706f5e4"}],"refused":"""
            + """[{"from":"team","file":".foundry/skills/broken-skill/SKILL.md","reason":"SkillDescriptionMissing"}]}""",
            await response.TextAsync());
    }

    [Fact]
    public async Task The_skills_of_the_team_space_are_listed_without_their_instructions()
    {
        using var response = await doubles.SendAsync(HttpMethod.Get, "/api/skills", Claire);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """{"skills":[{"name":"claims-tone","from":"team","kind":"skill","file":".foundry/skills/claims-tone/SKILL.md","description":"Tone of the claims","commit":"0a1b2c3d4e5f60718293a4b5c6d7e8f901234567"}],"refused":[]}""",
            await response.TextAsync());
    }

    [Fact]
    public async Task The_validation_of_an_edited_value_needs_its_item_and_its_path()
    {
        using var noPath = await host.SendAsync(HttpMethod.Post, "/api/proposals/p-1/items/validation", Claire,
            new { operation = "GET /orders/{id}", itemName = "nominal-1", value = "S" });

        Assert.Equal(HttpStatusCode.BadRequest, noPath.StatusCode);
        Assert.Equal(string.Empty, await noPath.TextAsync());
    }

    [Fact]
    public async Task The_validation_of_an_edited_value_of_an_unknown_proposal_is_not_found()
    {
        using var response = await host.SendAsync(HttpMethod.Post, "/api/proposals/p-1/items/validation", Claire,
            new { operation = "GET /orders/{id}", itemName = "nominal-1", path = "response.body.size", value = "XL" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
