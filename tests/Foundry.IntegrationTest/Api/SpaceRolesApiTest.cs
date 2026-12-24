using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The roles of a team space through the HTTP API (A2.2, principle 7): an administrator reads, gives and withdraws the role of
/// a group, whose name may hold a <c>/</c>, and the journal names them; what cannot be read is refused naming it; a member of
/// the team who does not administer the instance neither reads nor changes a role (403).
/// </summary>
public sealed class SpaceRolesApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Administrator = "foundry-admins";

    [Fact]
    public async Task An_administrator_gives_then_withdraws_the_role_of_a_group_and_the_journal_names_them()
    {
        const string Roles = "/api/admin/team-spaces/roles-team/roles";

        var (_, untouched) = await Send(HttpMethod.Get, Roles, Administrator);
        var (given, roles) = await Send(HttpMethod.Put, Roles, Administrator, new { kind = "group", name = "acme/auditors", role = "reader" });
        var (withdrawn, left) = await Send(HttpMethod.Delete, Roles + "?kind=group&name=acme%2Fauditors", Administrator);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (given, withdrawn));
        const string Team = """{"kind":"group","name":"roles-team","role":"contributor"}""";
        Assert.Equal($$"""{"space":"roles-team","roles":[{{Team}}],"decisions":[]}""", untouched.GetRawText());
        Assert.Equal($$"""[{{Team}},{"kind":"group","name":"acme/auditors","role":"reader"}]""", roles.GetProperty("roles").GetRawText());
        Assert.Equal($"[{Team}]", left.GetProperty("roles").GetRawText());
        Assert.Equal(["acme/auditors: reader -> ", "acme/auditors:  -> reader"], left.GetProperty("decisions").EnumerateArray().Select(Told));
        Assert.All(left.GetProperty("decisions").EnumerateArray(), decision => Assert.NotEmpty(decision.GetProperty("person").GetString()!));
    }

    [Fact]
    public async Task An_administrator_gives_a_role_to_a_person_by_their_address()
    {
        var (given, roles) = await Send(HttpMethod.Put, "/api/admin/team-spaces/persons-team/roles", Administrator, new { kind = "person", name = "Karim@acme.example", role = "reader" });
        var (refused, refusal) = await Send(HttpMethod.Put, "/api/admin/team-spaces/persons-team/roles", Administrator, new { kind = "person", name = "Karim", role = "reader" });

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.BadRequest, "MalformedRequest"), (given, refused, Proposals.Refusal(refusal)));
        Assert.Equal("""{"kind":"person","name":"karim@acme.example","role":"reader"}""", roles.GetProperty("roles")[1].GetRawText());
    }

    [Fact]
    public async Task An_administrator_chooses_among_the_team_spaces_known_to_Foundry()
    {
        await Send(HttpMethod.Put, "/api/admin/team-spaces/listed-team/roles", Administrator, new { kind = "group", name = "acme/auditors", role = "reader" });

        var (status, spaces) = await Send(HttpMethod.Get, "/api/admin/team-spaces", Administrator);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("listed-team", spaces.GetProperty("spaces").EnumerateArray().Select(space => space.GetString()));
    }

    [Theory]
    [InlineData("payments-team", "", "reader")]
    [InlineData("payments-team", "acme/auditors", "owner")]
    [InlineData("Payments%20Team", "acme/auditors", "reader")]
    public async Task A_space_a_group_or_a_role_that_cannot_be_read_is_refused(string space, string group, string role)
    {
        var (status, refusal) = await Send(HttpMethod.Put, $"/api/admin/team-spaces/{space}/roles", Administrator, new { kind = "group", name = group, role });

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("GET", "")]
    [InlineData("PUT", "")]
    [InlineData("DELETE", "?kind=group&name=payments-team")]
    public async Task A_member_of_the_team_who_does_not_administer_the_instance_is_refused(string method, string query)
    {
        var (status, refusal) = await Send(new HttpMethod(method), "/api/admin/team-spaces/payments-team/roles" + query, Proposals.TeamSpace,
            method == "PUT" ? new { kind = "group", name = "payments-team", role = "administrator" } : null);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (status, Proposals.Refusal(refusal)));
    }

    private static string Told(JsonElement decision) =>
        $"{decision.GetProperty("name")}: {decision.GetProperty("from")} -> {decision.GetProperty("to")}";

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        return await Proposals.SendAsync(client, request);
    }
}
